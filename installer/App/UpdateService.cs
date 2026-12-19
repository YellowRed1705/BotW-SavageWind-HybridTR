using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BotW.SavageWind.HybridTR.Setup;

internal static class AppBuildInfo
{
    // Read the version from the build metadata so future releases need no second hard-coded version edit.
    public static string CurrentVersion => Assembly.GetExecutingAssembly()
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.1.0-beta.6";
}

internal sealed record UpdateRelease(string Tag, string Version, string Body, string HtmlUrl, string ExeUrl, string ChecksumUrl, string Sha256);
internal sealed record UpdateCheckResult(UpdateRelease? Release, string Message);
internal sealed record StagedUpdate(string Path, string Sha256);

internal static class UpdateService
{
    // The repository is the user's real fork. The publisher creates it under the authenticated account.
    private const string RepositoryName = "BotW-SavageWind-HybridTR";
    private static string RepositoryOwner => Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(x => x.Key == "UpdateRepositoryOwner")?.Value ?? "YellowRed1705";
    private const string ExeAssetName = "BotW-SavageWind-HybridTR-Setup.exe";
    private const string ChecksumAssetName = "SHA256.txt";
    private const string ApplyScriptResource = "BotW.SavageWind.HybridTR.Setup.Updater.Apply-Update.ps1";
    private const long MaxExeBytes = 500L * 1024 * 1024;
    private static readonly HttpClient Http = CreateHttpClient();
    private static readonly Regex BetaVersion = new(@"^v?(?<major>\d+)\.(?<minor>\d+)\.(?<patch>\d+)-beta\.(?<beta>\d+)(?:\+[0-9A-Za-z.-]+)?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("BotW-SavageWind-HybridTR", AppBuildInfo.CurrentVersion));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }

    public static async Task<UpdateCheckResult> CheckForBetaAsync(CancellationToken cancellationToken = default)
    {
        string api = $"https://api.github.com/repos/{RepositoryOwner}/{RepositoryName}/releases?per_page=30";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        using var response = await Http.GetAsync(api, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return new UpdateCheckResult(null, "Henüz herkese açık bir Beta yayını bulunamadı.");
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: timeout.Token);
        var releases = new List<UpdateRelease>();

        foreach (var item in json.RootElement.EnumerateArray())
        {
            if (GetBool(item, "draft") || !GetBool(item, "prerelease")) continue;
            string tag = GetString(item, "tag_name");
            var versionMatch = BetaVersion.Match(tag);
            if (!versionMatch.Success) continue;
            string? exeUrl = null, checksumUrl = null, digest = null;
            if (!item.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) continue;
            foreach (var asset in assets.EnumerateArray())
            {
                string name = GetString(asset, "name");
                if (name.Equals(ExeAssetName, StringComparison.OrdinalIgnoreCase))
                {
                    exeUrl = GetString(asset, "browser_download_url");
                    digest = GetString(asset, "digest");
                }
                else if (name.Equals(ChecksumAssetName, StringComparison.OrdinalIgnoreCase))
                    checksumUrl = GetString(asset, "browser_download_url");
            }
            if (string.IsNullOrWhiteSpace(exeUrl) || string.IsNullOrWhiteSpace(checksumUrl)) continue;
            if (!IsTrustedReleaseAssetUrl(exeUrl) || !IsTrustedReleaseAssetUrl(checksumUrl))
                throw new InvalidDataException("Release dosyası beklenmeyen bir indirme adresi içeriyor.");
            string body = GetString(item, "body");
            string html = GetString(item, "html_url");
            releases.Add(new UpdateRelease(tag, tag.TrimStart('v', 'V'), body, html, exeUrl!, checksumUrl!, digest ?? ""));
        }

        var latest = releases.OrderByDescending(x => ParseVersion(x.Tag)).FirstOrDefault();
        if (latest is null) return new UpdateCheckResult(null, "Beta güncelleme bilgisi bulunamadı.");
        if (CompareVersions(latest.Tag, "v" + AppBuildInfo.CurrentVersion) <= 0)
            return new UpdateCheckResult(null, "Uygulama güncel. Kullanılan sürüm: v" + AppBuildInfo.CurrentVersion);

        string hash = latest.Sha256;
        if (!string.IsNullOrWhiteSpace(hash) && !hash.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("GitHub sürümünün SHA-256 bilgisi beklenen biçimde değil.");
        if (hash.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) hash = hash[7..];
        if (hash.Length != 64 || !hash.All(Uri.IsHexDigit)) hash = ""; // Fallback to the publisher's SHA256.txt asset.
        return new UpdateCheckResult(latest with { Sha256 = hash }, "Yeni Beta sürümü bulundu: " + latest.Tag);
    }

    public static async Task<StagedUpdate> DownloadAndStageAsync(UpdateRelease release, string runningExe, Action<string>? progress = null, CancellationToken cancellationToken = default)
    {
        if (!IsTrustedReleaseAssetUrl(release.ExeUrl) || !IsTrustedReleaseAssetUrl(release.ChecksumUrl))
            throw new InvalidDataException("Güncelleme için güvenilmeyen Release indirme adresi reddedildi.");
        EnsureTargetDirectoryWritable(runningExe);
        string tempRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BotW-SavageWind-HybridTR", "updates");
        Directory.CreateDirectory(tempRoot);
        string id = Guid.NewGuid().ToString("N");
        string downloadedExe = Path.Combine(tempRoot, "download-" + id + ".exe");
        string checksumFile = Path.Combine(tempRoot, "checksum-" + id + ".txt");
        string stage = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(runningExe))!, ".BotW-SavageWind-HybridTR-update-" + id + ".exe");
        try
        {
            progress?.Invoke("SHA-256 bilgisi alınıyor...");
            string checksumText = await Http.GetStringAsync(release.ChecksumUrl, cancellationToken);
            await File.WriteAllTextAsync(checksumFile, checksumText, new UTF8Encoding(false), cancellationToken);
            var match = Regex.Match(checksumText, @"(?i)\b([a-f0-9]{64})\b");
            if (!match.Success) throw new InvalidDataException("Release içindeki SHA256.txt dosyasında geçerli SHA-256 bulunamadı.");
            string expected = match.Groups[1].Value.ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(release.Sha256) && !expected.Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("GitHub asset digest ile SHA256.txt birbirini tutmuyor.");

            progress?.Invoke("Yeni kurulum dosyası indiriliyor...");
            using (var response = await Http.GetAsync(release.ExeUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                response.EnsureSuccessStatusCode();
                long? size = response.Content.Headers.ContentLength;
                if (size.HasValue && (size.Value <= 0 || size.Value > MaxExeBytes)) throw new InvalidDataException("Güncelleme dosyasının boyutu güvenli sınır dışında.");
                await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
                await using var destination = new FileStream(downloadedExe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 128, useAsync: true);
                byte[] buffer = new byte[1024 * 128];
                long total = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    total += read;
                    if (total > MaxExeBytes) throw new InvalidDataException("Güncelleme dosyası izin verilen boyutu aştı.");
                    await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
                await destination.FlushAsync(cancellationToken);
            }

            progress?.Invoke("Dosya bütünlüğü doğrulanıyor...");
            string actual = await ComputeSha256Async(downloadedExe, cancellationToken);
            if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("İndirilen EXE'nin SHA-256 değeri eşleşmiyor. Mevcut uygulama değiştirilmedi.");

            // Stage on the same volume as the running executable so final replacement is a local move.
            File.Copy(downloadedExe, stage, overwrite: false);
            string stagedHash = await ComputeSha256Async(stage, cancellationToken);
            if (!stagedHash.Equals(expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Hazırlanan güncelleme kopyasının SHA-256 değeri eşleşmiyor.");
            progress?.Invoke("Güncelleme hazır. Mevcut uygulama henüz değiştirilmedi.");
            return new StagedUpdate(stage, expected);
        }
        catch
        {
            TryDelete(stage);
            throw;
        }
        finally
        {
            TryDelete(downloadedExe);
            TryDelete(checksumFile);
        }
    }

    public static void EnsureTargetDirectoryWritable(string runningExe)
    {
        string full = Path.GetFullPath(runningExe);
        if (!File.Exists(full)) throw new FileNotFoundException("Çalışan uygulama dosyası bulunamadı.", full);
        string directory = Path.GetDirectoryName(full)!;
        string probe = Path.Combine(directory, ".hybridtr-write-test-" + Guid.NewGuid().ToString("N"));
        try { using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { } }
        catch (Exception ex) { throw new UnauthorizedAccessException("Güncelleme için uygulamanın bulunduğu klasöre yazma izni gerekiyor. Uygulamayı yazma izni olan bir klasöre taşıyıp yeniden açın. Yönetici izni otomatik istenmedi.", ex); }
        finally { TryDelete(probe); }
    }

    public static void LaunchApplyHelper(string runningExe, string stagedExe, string expectedSha256)
    {
        string helperDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BotW-SavageWind-HybridTR", "updates");
        Directory.CreateDirectory(helperDir);
        string helper = Path.Combine(helperDir, "Apply-Update-" + Guid.NewGuid().ToString("N") + ".ps1");
        using Stream? resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(ApplyScriptResource);
        if (resource is null) throw new FileNotFoundException("Güncelleme uygulayıcı bileşeni EXE içinde bulunamadı.");
        using (var output = new FileStream(helper, FileMode.CreateNew, FileAccess.Write, FileShare.None)) resource.CopyTo(output);

        string backupRoot = Path.Combine(helperDir, "backups");
        string backup = Path.Combine(backupRoot, Path.GetFileNameWithoutExtension(runningExe) + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N") + ".exe");
        var start = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        start.ArgumentList.Add("-NoLogo");
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-ExecutionPolicy");
        start.ArgumentList.Add("Bypass");
        start.ArgumentList.Add("-File");
        start.ArgumentList.Add(helper);
        start.ArgumentList.Add("-WaitForPid");
        start.ArgumentList.Add(Environment.ProcessId.ToString());
        start.ArgumentList.Add("-TargetExe");
        start.ArgumentList.Add(Path.GetFullPath(runningExe));
        start.ArgumentList.Add("-StagedExe");
        start.ArgumentList.Add(Path.GetFullPath(stagedExe));
        start.ArgumentList.Add("-ExpectedSha256");
        start.ArgumentList.Add(expectedSha256);
        start.ArgumentList.Add("-BackupExe");
        start.ArgumentList.Add(backup);
        try
        {
            if (Process.Start(start) is null) throw new InvalidOperationException("Güncelleme uygulayıcısı başlatılamadı.");
        }
        catch
        {
            TryDelete(helper);
            TryDelete(stagedExe);
            throw;
        }
    }

    public static string FormatReleaseNotes(string body)
    {
        string value = (body ?? string.Empty).Trim();
        if (value.Length == 0) return "Sürüm notu eklenmemiş.";
        return value.Length > 1400 ? value[..1400] + "\n…" : value;
    }

    private static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 128, useAsync: true);
        byte[] hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static (int Major, int Minor, int Patch, int Beta) ParseVersion(string tag)
    {
        var match = BetaVersion.Match(tag);
        if (!match.Success) throw new InvalidDataException("Beta sürüm etiketi geçersiz: " + tag);
        return (int.Parse(match.Groups["major"].Value), int.Parse(match.Groups["minor"].Value), int.Parse(match.Groups["patch"].Value), int.Parse(match.Groups["beta"].Value));
    }

    private static int CompareVersions(string left, string right) => ParseVersion(left).CompareTo(ParseVersion(right));
    internal static bool IsTrustedReleaseAssetUrl(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
            || !uri.IsDefaultPort
            || !string.IsNullOrEmpty(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment))
            return false;

        string[] segments = uri.Segments;
        // Canonical route: /owner/repository/releases/download/{beta-tag}/{asset}
        // Requiring the exact segment count prevents nested trailing paths.
        if (segments.Length != 7
            || segments[0] != "/"
            || !segments[1].TrimEnd('/').Equals(RepositoryOwner, StringComparison.OrdinalIgnoreCase)
            || !segments[2].TrimEnd('/').Equals(RepositoryName, StringComparison.OrdinalIgnoreCase)
            || !segments[3].TrimEnd('/').Equals("releases", StringComparison.OrdinalIgnoreCase)
            || !segments[4].TrimEnd('/').Equals("download", StringComparison.OrdinalIgnoreCase))
            return false;

        string tag = Uri.UnescapeDataString(segments[5].TrimEnd('/'));
        if (!BetaVersion.IsMatch(tag)) return false;

        string assetName = Uri.UnescapeDataString(segments[6]);
        if (assetName.Contains('/') || assetName.Contains('\\')) return false;
        return assetName.Equals(ExeAssetName, StringComparison.OrdinalIgnoreCase)
            || assetName.Equals(ChecksumAssetName, StringComparison.OrdinalIgnoreCase);
    }
    private static string GetString(JsonElement element, string name) => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
    private static bool GetBool(JsonElement element, string name) => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
    private static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }
}
