using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;
using BotW.SavageWind.HybridTR.Setup;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace BotW.SavageWind.HybridTR.Browser;

internal static class BrowserServerProgram
{
    private const string MutexName = @"Local\BotW-SavageWind-HybridTR-Browser";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    [STAThread]
    private static async Task<int> Main(string[] args)
    {
        if (!OperatingSystem.IsWindows())
            return 2;

        using var mutex = new Mutex(true, MutexName, out bool isNewInstance);
        if (!isNewInstance)
        {
            OpenExistingSession();
            return 0;
        }

        try
        {
            await RunServerAsync(args.Contains("--no-browser", StringComparer.OrdinalIgnoreCase));
            return 0;
        }
        catch (Exception ex)
        {
            WriteLog("Sunucu başlatılamadı: " + ex);
            MessageBox.Show(
                "Hibrit Yama arayüzü başlatılamadı.\n\nAyrıntılar:\n" + ex.Message,
                "BotW Savage Wind HybridTR",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 1;
        }
    }

    private static async Task RunServerAsync(bool suppressBrowser)
    {
        string token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = AppContext.BaseDirectory,
            WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
        });
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));

        var settings = new BrowserSettingsStore();
        var operations = new OperationManager();

        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton(operations);

        var app = builder.Build();

        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/api") &&
                context.Request.Path != "/api/health")
            {
                string supplied = context.Request.Headers["X-HybridTR-Session"].ToString();
                byte[] expectedBytes = Encoding.UTF8.GetBytes(token);
                byte[] suppliedBytes = Encoding.UTF8.GetBytes(supplied);
                if (suppliedBytes.Length != expectedBytes.Length ||
                    !CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new { message = "Oturum doğrulanamadı. Kurulum arayüzünü BAT dosyasından yeniden açın." });
                    return;
                }

                if (HttpMethods.IsPost(context.Request.Method))
                {
                    string origin = context.Request.Headers["Origin"].ToString();
                    if (!string.IsNullOrWhiteSpace(origin))
                    {
                        bool sameOrigin = Uri.TryCreate(origin, UriKind.Absolute, out var originUri)
                            && originUri.IsLoopback
                            && string.Equals(originUri.Host, context.Request.Host.Host, StringComparison.OrdinalIgnoreCase)
                            && originUri.Port == context.Request.Host.Port;
                        if (!sameOrigin)
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return;
                        }
                    }
                }
            }

            await next();
        });

        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapGet("/api/health", () => Results.Ok(new { ok = true }));
        app.MapGet("/api/status", (BrowserSettingsStore store) =>
        {
            var current = store.Load();
            bool valid = !string.IsNullOrWhiteSpace(current.LastGameExe)
                && GameLocator.Validate(current.LastGameExe, out _);
            bool hasBackup = valid && InstallerEngine.HasExistingStandaloneInstall(current.LastGameExe!);

            return Results.Ok(new
            {
                version = AppVersion.Current,
                selectedGameExe = valid ? current.LastGameExe : null,
                launcherTurkish = current.LauncherTurkish,
                uiLanguage = current.UiLanguage,
                gameValid = valid,
                canRestorePatch = hasBackup,
                canRollbackApp = BrowserUpdateService.FindLatestBackup() is not null
            });
        });

        app.MapGet("/api/games/detect", (BrowserSettingsStore store, OperationManager manager) =>
        {
            var preferredExe = store.Load().LastGameExe;
            var operation = manager.TryStart("detect", (progress, log) =>
            {
                log("Hızlı oyun bulma işlemi başlatıldı.");
                var candidates = GameLocator.FindCandidates(preferredExe, log, progress);
                if (candidates.Count == 1)
                    store.Save(store.Load() with { LastGameExe = candidates[0] });

                string message = candidates.Count switch
                {
                    0 => "Doğrulanmış SavageWind kurulumu bulunamadı. Gözat ile savagewind.exe dosyasını seçin.",
                    1 => "SavageWind kurulumu bulundu ve doğrulandı.",
                    _ => candidates.Count + " geçerli SavageWind kurulumu bulundu. Kullanacağınız klasörü seçin."
                };
                return new OperationResult(true, message, new
                {
                    candidates,
                    selectedGameExe = candidates.Count == 1 ? candidates[0] : store.Load().LastGameExe,
                    message
                });
            }, out string? error);

            return operation is null
                ? Results.Conflict(new { message = error ?? "Başka bir işlem devam ediyor." })
                : Results.Accepted("/api/operations/" + operation.Id, operation.Snapshot());
        });

        app.MapPost("/api/games/select", (SelectGameRequest request, BrowserSettingsStore store) =>
        {
            if (!GameLocator.Validate(request.ExePath ?? "", out string reason))
                return Results.BadRequest(new { message = reason });

            string fullPath = Path.GetFullPath(request.ExePath!);
            store.Save(store.Load() with { LastGameExe = fullPath });
            return Results.Ok(new { selectedGameExe = fullPath, canRestorePatch = InstallerEngine.HasExistingStandaloneInstall(fullPath) });
        });

        app.MapPost("/api/games/browse", async (BrowserSettingsStore store) =>
        {
            string? selected = await BrowseForGameAsync();
            if (selected is null)
                return Results.Ok(new { cancelled = true });

            if (!GameLocator.Validate(selected, out string reason))
                return Results.BadRequest(new { message = reason });

            string fullPath = Path.GetFullPath(selected);
            store.Save(store.Load() with { LastGameExe = fullPath });
            return Results.Ok(new { cancelled = false, selectedGameExe = fullPath, canRestorePatch = InstallerEngine.HasExistingStandaloneInstall(fullPath) });
        });

        app.MapPost("/api/preferences", (PreferenceRequest request, BrowserSettingsStore store) =>
        {
            string language = string.Equals(request.UiLanguage, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "tr";
            store.Save(store.Load() with
            {
                UiLanguage = language,
                LauncherTurkish = request.LauncherTurkish
            });
            return Results.Ok();
        });

        app.MapPost("/api/install", (InstallRequest request, BrowserSettingsStore store, OperationManager manager) =>
        {
            string? exe = store.Load().LastGameExe;
            if (string.IsNullOrWhiteSpace(exe))
                return Results.BadRequest(new { message = "Önce SavageWind oyun klasörünü seçin." });
            if (!GameLocator.Validate(exe, out string reason))
                return Results.BadRequest(new { message = reason });

            var operation = manager.TryStart("install", (progress, log) =>
                InstallerEngine.Install(exe, request.LauncherTurkish, progress, log), out string? error);

            return operation is null
                ? Results.Conflict(new { message = error ?? "Başka bir işlem devam ediyor." })
                : Results.Accepted("/api/operations/" + operation.Id, operation.Snapshot());
        });

        app.MapPost("/api/restore", (BrowserSettingsStore store, OperationManager manager) =>
        {
            string? exe = store.Load().LastGameExe;
            if (string.IsNullOrWhiteSpace(exe))
                return Results.BadRequest(new { message = "Önce SavageWind oyun klasörünü seçin." });
            if (!GameLocator.Validate(exe, out string reason))
                return Results.BadRequest(new { message = reason });
            if (!InstallerEngine.HasExistingStandaloneInstall(exe))
                return Results.BadRequest(new { message = "Bu oyun klasörü için geri alınabilecek bir yama yedeği bulunamadı." });

            var operation = manager.TryStart("restore", (_, log) =>
            {
                log("Seçili SavageWind kurulumu geri yükleniyor.");
                return InstallerEngine.RestoreLast(exe);
            }, out string? error);

            return operation is null
                ? Results.Conflict(new { message = error ?? "Başka bir işlem devam ediyor." })
                : Results.Accepted("/api/operations/" + operation.Id, operation.Snapshot());
        });

        app.MapGet("/api/operations/{id}", (string id, OperationManager manager) =>
        {
            var operation = manager.Get(id);
            return operation is null ? Results.NotFound() : Results.Ok(operation.Snapshot());
        });

        app.MapPost("/api/games/launch", (BrowserSettingsStore store) =>
        {
            string? exe = store.Load().LastGameExe;
            if (string.IsNullOrWhiteSpace(exe))
                return Results.BadRequest(new { message = "Önce geçerli bir SavageWind kurulumu seçin." });
            if (!GameLocator.Validate(exe, out string reason))
                return Results.BadRequest(new { message = reason });

            Process.Start(new ProcessStartInfo(exe)
            {
                WorkingDirectory = Path.GetDirectoryName(exe)!,
                UseShellExecute = true
            });
            return Results.Ok(new { message = "SavageWind başlatıldı." });
        });

        app.MapGet("/api/updates/check", async () =>
        {
            var update = await BrowserUpdateService.CheckLatestAsync();
            return Results.Ok(new
            {
                available = update.Available,
                currentVersion = update.CurrentVersion,
                latestTag = update.LatestTag,
                releaseNotes = update.ReleaseNotes,
                message = update.Message,
                canRollback = BrowserUpdateService.FindLatestBackup() is not null
            });
        });

        app.MapPost("/api/updates/install", async (IHostApplicationLifetime lifetime, OperationManager manager) =>
        {
            if (manager.IsRunning)
                return Results.Conflict(new { message = "Kurulum veya geri alma işlemi devam ederken uygulama güncellenemez." });

            var update = await BrowserUpdateService.CheckLatestAsync();
            if (!update.Available || update.LatestTag is null)
                return Results.BadRequest(new { message = update.Message });

            await BrowserUpdateService.DownloadAndLaunchAsync(update);
            _ = Task.Run(async () =>
            {
                await Task.Delay(900);
                lifetime.StopApplication();
            });

            return Results.Ok(new { message = "Güncelleme doğrulandı. Önceki sürüm yedeklenerek uygulanıyor." });
        });

        app.MapPost("/api/updates/rollback", (IHostApplicationLifetime lifetime, OperationManager manager) =>
        {
            if (manager.IsRunning)
                return Results.Conflict(new { message = "Kurulum veya geri alma işlemi devam ederken uygulama sürümü değiştirilemez." });

            if (BrowserUpdateService.FindLatestBackup() is null)
                return Results.BadRequest(new { message = "Geri döndürülebilecek bir uygulama sürümü yedeği bulunamadı." });

            BrowserUpdateService.LaunchRollback();
            _ = Task.Run(async () =>
            {
                await Task.Delay(900);
                lifetime.StopApplication();
            });

            return Results.Ok(new { message = "Önceki uygulama sürümü geri yükleniyor." });
        });

        app.MapPost("/api/exit", (IHostApplicationLifetime lifetime, OperationManager manager) =>
        {
            if (manager.IsRunning)
                return Results.Conflict(new { message = "Bir işlem devam ederken uygulama kapatılamaz." });

            _ = Task.Run(async () =>
            {
                await Task.Delay(650);
                await BrowserHost.CloseAsync();
                lifetime.StopApplication();
            });
            return Results.Ok(new { message = "Tarayıcı penceresi ve yerel sunucu kapatılıyor." });
        });

        app.MapFallbackToFile("index.html");

        await app.StartAsync();

        var server = app.Services.GetRequiredService<IServer>();
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses;
        string? baseAddress = addresses?.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(baseAddress))
            throw new InvalidOperationException("Yerel web sunucusunun adresi alınamadı.");

        string launchUrl = baseAddress.TrimEnd('/') + "/?session=" + Uri.EscapeDataString(token);
        BrowserSession.Save(launchUrl);

        if (!suppressBrowser)
        {
            try
            {
                Process? browserProcess = BrowserHost.Launch(launchUrl);
                BrowserHost.MonitorClose(browserProcess, app.Lifetime);
            }
            catch (Exception ex)
            {
                WriteLog("Tarayıcı açılamadı: " + ex.Message);
                throw new InvalidOperationException("Varsayılan tarayıcı açılamadı. BAT dosyasını yeniden çalıştırın.", ex);
            }
        }

        try
        {
            await app.WaitForShutdownAsync();
        }
        finally
        {
            BrowserSession.Delete();
            await app.DisposeAsync();
        }
    }

    private static async Task<string?> BrowseForGameAsync()
    {
        var completion = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                using var dialog = new OpenFileDialog
                {
                    Title = "SavageWind.exe dosyasını seçin",
                    Filter = "SavageWind (savagewind.exe)|savagewind.exe|Tüm dosyalar (*.*)|*.*",
                    CheckFileExists = true,
                    Multiselect = false,
                    FileName = "savagewind.exe"
                };

                completion.TrySetResult(dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null);
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        return await completion.Task;
    }

    private static void OpenExistingSession()
    {
        try
        {
            string? url = BrowserSession.Load();
            if (url is not null)
                BrowserHost.Launch(url);
        }
        catch (Exception ex)
        {
            WriteLog("Mevcut arayüz açılamadı: " + ex.Message);
        }
    }

    private static void WriteLog(string message)
    {
        try
        {
            Directory.CreateDirectory(BrowserPaths.LogDirectory);
            File.AppendAllText(
                Path.Combine(BrowserPaths.LogDirectory, "browser-server.log"),
                "[" + DateTime.Now.ToString("s") + "] " + message + Environment.NewLine,
                Encoding.UTF8);
        }
        catch { }
    }
}

internal static class AppVersion
{
    public static string Current =>
        typeof(BrowserServerProgram).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "0.1.0-beta.8-browser.1";
}

internal static class BrowserPaths
{
    public static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BotW-SavageWind-HybridTR", "Browser");
    public static string LogDirectory => Path.Combine(DataDirectory, "Logs");
    public static string SessionFile => Path.Combine(DataDirectory, "server-session.json");
}

internal sealed record BrowserSettings(string? LastGameExe, bool LauncherTurkish, string UiLanguage);

internal sealed class BrowserSettingsStore
{
    private readonly string _file = Path.Combine(BrowserPaths.DataDirectory, "settings.json");

    public BrowserSettings Load()
    {
        try
        {
            if (File.Exists(_file))
                return JsonSerializer.Deserialize<BrowserSettings>(File.ReadAllText(_file), new JsonSerializerOptions(JsonSerializerDefaults.Web))
                    ?? new BrowserSettings(null, true, "tr");
        }
        catch { }
        return new BrowserSettings(null, true, "tr");
    }

    public void Save(BrowserSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        string temp = _file + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }), new UTF8Encoding(false));
            if (File.Exists(_file)) File.Replace(temp, _file, null);
            else File.Move(temp, _file);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}

internal static class BrowserSession
{
    public static void Save(string url)
    {
        Directory.CreateDirectory(BrowserPaths.DataDirectory);
        File.WriteAllText(BrowserPaths.SessionFile, JsonSerializer.Serialize(new
        {
            url,
            pid = Environment.ProcessId,
            createdUtc = DateTimeOffset.UtcNow
        }), new UTF8Encoding(false));
    }

    public static string? Load()
    {
        if (!File.Exists(BrowserPaths.SessionFile)) return null;
        using var doc = JsonDocument.Parse(File.ReadAllText(BrowserPaths.SessionFile));
        var root = doc.RootElement;
        if (!root.TryGetProperty("pid", out var pidElement) || !pidElement.TryGetInt32(out int pid))
            return null;
        try { using var process = Process.GetProcessById(pid); if (process.HasExited) return null; }
        catch { return null; }
        return root.TryGetProperty("url", out var urlElement) ? urlElement.GetString() : null;
    }

    public static void Delete()
    {
        try { if (File.Exists(BrowserPaths.SessionFile)) File.Delete(BrowserPaths.SessionFile); } catch { }
    }
}

internal static class BrowserHost
{
    private static readonly object Sync = new();
    private static Process? _managedProcess;

    public static Process? Launch(string url)
    {
        string? browserPath = FindBrowser();
        if (browserPath is null)
        {
            // Fallback for unusual Windows installations without Edge or Chrome.
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            return null;
        }

        string profile = Path.Combine(BrowserPaths.DataDirectory, "ManagedBrowserProfile");
        Directory.CreateDirectory(profile);
        var start = new ProcessStartInfo(browserPath)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(browserPath)!
        };
        start.ArgumentList.Add("--app=" + url);
        start.ArgumentList.Add("--user-data-dir=" + profile);
        start.ArgumentList.Add("--no-first-run");
        start.ArgumentList.Add("--no-default-browser-check");
        start.ArgumentList.Add("--disable-background-mode");

        var process = Process.Start(start)
            ?? throw new InvalidOperationException("Ayrı uygulama penceresi başlatılamadı.");
        lock (Sync) _managedProcess = process;
        return process;
    }

    public static void MonitorClose(Process? process, IHostApplicationLifetime lifetime)
    {
        if (process is null) return;
        _ = Task.Run(async () =>
        {
            try
            {
                await process.WaitForExitAsync();
                if (!lifetime.ApplicationStopping.IsCancellationRequested)
                    lifetime.StopApplication();
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        });
    }

    public static async Task CloseAsync()
    {
        Process? process;
        lock (Sync) process = _managedProcess;
        if (process is null) return;

        try
        {
            if (process.HasExited) return;
            try { process.CloseMainWindow(); } catch { }

            using var graceful = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try { await process.WaitForExitAsync(graceful.Token); }
            catch (OperationCanceledException) { }

            if (!process.HasExited)
            {
                // A dedicated profile isolates this process tree from the user's regular browser.
                process.Kill(entireProcessTree: true);
                using var forced = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try { await process.WaitForExitAsync(forced.Token); }
                catch (OperationCanceledException) { }
            }
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception ex)
        {
            try
            {
                Directory.CreateDirectory(BrowserPaths.LogDirectory);
                File.AppendAllText(Path.Combine(BrowserPaths.LogDirectory, "browser-server.log"),
                    "[" + DateTime.Now.ToString("s") + "] Tarayıcı kapatılamadı: " + ex.Message + Environment.NewLine,
                    Encoding.UTF8);
            }
            catch { }
        }
        finally
        {
            lock (Sync)
            {
                if (ReferenceEquals(_managedProcess, process))
                    _managedProcess = null;
            }
        }
    }

    private static string? FindBrowser()
    {
        string[] roots =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };
        string[] relativePaths =
        {
            Path.Combine("Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine("Google", "Chrome", "Application", "chrome.exe")
        };
        return roots
            .Where(root => !string.IsNullOrWhiteSpace(root))
            .SelectMany(root => relativePaths.Select(relative => Path.Combine(root, relative)))
            .FirstOrDefault(File.Exists);
    }
}

internal sealed record SelectGameRequest(string? ExePath);
internal sealed record InstallRequest(bool LauncherTurkish);
internal sealed record PreferenceRequest(string? UiLanguage, bool LauncherTurkish);

internal sealed class OperationManager
{
    private readonly ConcurrentDictionary<string, OperationState> _operations = new();
    private int _running;

    public bool IsRunning => Volatile.Read(ref _running) != 0;

    public OperationState? TryStart(
        string kind,
        Func<Action<int>, Action<string>, OperationResult> action,
        out string? error)
    {
        error = null;
        if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
        {
            error = "Başka bir işlem devam ediyor. Önce mevcut işlemin tamamlanmasını bekleyin.";
            return null;
        }

        var state = new OperationState(kind);
        _operations[state.Id] = state;

        foreach (var pair in _operations.OrderBy(x => x.Value.CreatedUtc).Take(Math.Max(0, _operations.Count - 20)))
            _operations.TryRemove(pair.Key, out _);

        _ = Task.Run(() =>
        {
            try
            {
                var result = action(state.SetProgress, state.AppendLog);
                state.SetData(result.Data);
                state.Complete(result.Success, result.Message);
            }
            catch (Exception ex)
            {
                state.AppendLog(ex.ToString());
                state.Complete(false, ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _running, 0);
            }
        });

        return state;
    }

    public OperationState? Get(string id) => _operations.TryGetValue(id, out var state) ? state : null;
}

internal sealed class OperationState
{
    private readonly object _sync = new();
    private readonly List<string> _logs = new();
    private bool _running = true;
    private bool? _success;
    private int _progress;
    private bool _progressReported;
    private object? _data;
    private string _message = "İşlem başlatıldı.";
    private DateTimeOffset? _finishedUtc;

    public OperationState(string kind)
    {
        Id = Guid.NewGuid().ToString("N");
        Kind = kind;
        CreatedUtc = DateTimeOffset.UtcNow;
        AppendLog(kind switch
        {
            "install" => "Kurulum işlemi başlatıldı.",
            "restore" => "Yama geri alma işlemi başlatıldı.",
            "detect" => "Oyun taraması başlatıldı.",
            _ => "İşlem başlatıldı."
        });
    }

    public string Id { get; }
    public string Kind { get; }
    public DateTimeOffset CreatedUtc { get; }

    public void SetProgress(int progress)
    {
        lock (_sync)
        {
            _progressReported = true;
            _progress = Math.Clamp(progress, 0, 100);
        }
    }

    public void SetData(object? data)
    {
        lock (_sync) _data = data;
    }

    public void AppendLog(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        lock (_sync)
        {
            _logs.Add("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message);
            if (_logs.Count > 300) _logs.RemoveAt(0);
            _message = message;
        }
    }

    public void Complete(bool success, string message)
    {
        lock (_sync)
        {
            _running = false;
            _success = success;
            if (success && _progressReported) _progress = 100;
            _message = message;
            _finishedUtc = DateTimeOffset.UtcNow;
            _logs.Add("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message);
        }
    }

    public object Snapshot()
    {
        lock (_sync)
        {
            return new
            {
                id = Id,
                kind = Kind,
                running = _running,
                success = _success,
                progress = _progressReported ? _progress : (int?)null,
                message = _message,
                data = _data,
                logs = _logs.ToArray(),
                createdUtc = CreatedUtc,
                finishedUtc = _finishedUtc
            };
        }
    }
}
