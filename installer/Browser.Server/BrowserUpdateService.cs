using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BotW.SavageWind.HybridTR.Browser;

internal sealed record BrowserUpdateInfo(
    bool Available,
    string CurrentVersion,
    string? LatestTag,
    string ReleaseNotes,
    string Message,
    string? PackageUrl,
    string? ChecksumUrl,
    string? ExpectedSha256);

internal static class BrowserUpdateService
{
    private const string Owner = "YellowRed1705";
    private const string Repository = "BotW-SavageWind-HybridTR";
    private const string PackageName = "BotW-SavageWind-HybridTR-Browser.zip";
    private const string ChecksumName = "SHA256.txt";
    private const long MaxPackageBytes = 700L * 1024 * 1024;
    private static readonly HttpClient Http = CreateClient();
    private static readonly Regex VersionPattern = new(
        @"^v?(?<major>\d+)\.(?<minor>\d+)\.(?<patch>\d+)-beta\.(?<beta>\d+)(?:[-+][0-9A-Za-z.-]+)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(20) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("BotW-SavageWind-HybridTR-Browser", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }

    public static async Task<BrowserUpdateInfo> CheckLatestAsync(CancellationToken cancellationToken = default)
    {
        string current = AppVersion.Current;
        string apiUrl = "https://api.github.com/repos/" + Owner + "/" + Repository + "/releases?per_page=30";
        using var response = await Http.GetAsync(apiUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("GitHub sürüm yanıtı beklenen biçimde değil.");

        foreach (var release in document.RootElement.EnumerateArray())
        {
            if (GetBool(release, "draft") || !GetBool(release, "prerelease"))
                continue;

            string tag = GetString(release, "tag_name");
            if (!IsValidTag(tag) || CompareVersions(tag, current) <= 0)
                continue;

            string htmlUrl = GetString(release, "html_url");
            if (!string.Equals(htmlUrl, "https://github.com/" + Owner + "/" + Repository + "/releases/tag/" + tag, StringComparison.Ordinal))
                continue;

            var assets = release.TryGetProperty("assets", out var assetArray) && assetArray.ValueKind == JsonValueKind.Array
                ? assetArray.EnumerateArray().ToArray()
                : Array.Empty<JsonElement>();

            string packageExpected = "https://github.com/" + Owner + "/" + Repository + "/releases/download/" + tag + "/" + PackageName;
            string checksumExpected = "https://github.com/" + Owner + "/" + Repository + "/releases/download/" + tag + "/" + ChecksumName;

            string packageUrl = assets.Select(x => new { Name = GetString(x, "name"), Url = GetString(x, "browser_download_url") })
                .Where(x => x.Name == PackageName && x.Url == packageExpected)
                .Select(x => x.Url).FirstOrDefault() ?? "";
            string checksumUrl = assets.Select(x => new { Name = GetString(x, "name"), Url = GetString(x, "browser_download_url") })
                .Where(x => x.Name == ChecksumName && x.Url == checksumExpected)
                .Select(x => x.Url).FirstOrDefault() ?? "";

            if (packageUrl.Length == 0 || checksumUrl.Length == 0)
                continue;

            string notes = GetString(release, "body");
            return new BrowserUpdateInfo(
                true,
                current,
                tag,
                notes,
                "Yeni tarayıcı sürümü bulundu: " + tag,
                packageUrl,
                checksumUrl,
                null);
        }

        return new BrowserUpdateInfo(
            false,
            current,
            null,
            "",
            "Henüz bu tarayıcı arayüzünü içeren daha yeni bir Beta yayımlanmadı.",
            null,
            null,
            null);
    }

    public static async Task DownloadAndLaunchAsync(BrowserUpdateInfo update, CancellationToken cancellationToken = default)
    {
        if (!update.Available || update.LatestTag is null || update.PackageUrl is null || update.ChecksumUrl is null)
            throw new InvalidOperationException("Güncellenecek güvenilir bir tarayıcı paketi bulunamadı.");

        string expectedPackageUrl = "https://github.com/" + Owner + "/" + Repository + "/releases/download/" + update.LatestTag + "/" + PackageName;
        string expectedChecksumUrl = "https://github.com/" + Owner + "/" + Repository + "/releases/download/" + update.LatestTag + "/" + ChecksumName;
        if (!string.Equals(update.PackageUrl, expectedPackageUrl, StringComparison.Ordinal) ||
            !string.Equals(update.ChecksumUrl, expectedChecksumUrl, StringComparison.Ordinal))
            throw new InvalidDataException("Güncelleme kaynağı izin verilen resmi Release adresi değil.");

        string checksumText = await Http.GetStringAsync(update.ChecksumUrl, cancellationToken);
        var match = Regex.Match(checksumText,
            @"(?im)^\s*(?<sha>[a-f0-9]{64})\s+\*?" + Regex.Escape(PackageName) + @"\s*$");
        if (!match.Success)
            throw new InvalidDataException("Tarayıcı paketi için SHA-256 kaydı bulunamadı.");

        string expectedSha = match.Groups["sha"].Value.ToLowerInvariant();
        string updateDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BotW-SavageWind-HybridTR", "BrowserUpdates");
        Directory.CreateDirectory(updateDirectory);
        string stagedZip = Path.Combine(updateDirectory, "browser-update-" + Guid.NewGuid().ToString("N") + ".zip");

        using (var response = await Http.GetAsync(update.PackageUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
        {
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is long length && length > MaxPackageBytes)
                throw new InvalidDataException("Güncelleme paketi izin verilen boyuttan büyük.");

            await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var output = new FileStream(stagedZip, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 128, true);
            byte[] buffer = new byte[1024 * 128];
            long total = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
            {
                total += read;
                if (total > MaxPackageBytes)
                    throw new InvalidDataException("Güncelleme paketi izin verilen boyuttan büyük.");
                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }

        string actualSha;
        await using (var packageStream = File.OpenRead(stagedZip))
        {
            actualSha = Convert.ToHexString(await SHA256.HashDataAsync(packageStream, cancellationToken)).ToLowerInvariant();
        }

        if (!string.Equals(expectedSha, actualSha, StringComparison.OrdinalIgnoreCase))
        {
            TryDelete(stagedZip);
            throw new InvalidDataException("İndirilen tarayıcı paketi SHA-256 kontrolünü geçemedi.");
        }

        LaunchHelper(new[]
        {
            "-WaitForPid", Environment.ProcessId.ToString(),
            "-InstallRoot", AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            "-StagedZip", stagedZip,
            "-ExpectedSha256", expectedSha,
            "-VersionTag", update.LatestTag
        });
    }

    public static string? FindLatestBackup()
    {
        try
        {
            string root = Path.Combine(
                AppContext.BaseDirectory,
                "Data", "Backups", "PreviousVersions");
            if (!Directory.Exists(root)) return null;
            return Directory.GetDirectories(root)
                .Where(path =>
                    File.Exists(Path.Combine(path, "backup.json")) &&
                    File.Exists(Path.Combine(path, "AppFiles", "HybridTR.Server.exe")))
                .OrderByDescending(Directory.GetLastWriteTimeUtc)
                .FirstOrDefault();
        }
        catch { return null; }
    }

    public static void LaunchRollback()
    {
        if (FindLatestBackup() is null)
            throw new InvalidOperationException("Geri döndürülebilecek bir uygulama sürümü yedeği bulunamadı.");

        LaunchHelper(new[]
        {
            "-WaitForPid", Environment.ProcessId.ToString(),
            "-InstallRoot", AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            "-Rollback"
        });
    }

    private static void LaunchHelper(IEnumerable<string> arguments)
    {
        string sourceScript = Path.Combine(AppContext.BaseDirectory, "Updater", "Apply-Browser-Update.ps1");
        if (!File.Exists(sourceScript))
            throw new FileNotFoundException("Güncelleme yardımcı betiği bulunamadı.", sourceScript);

        string helperDirectory = Path.Combine(Path.GetTempPath(), "HybridTR-Update-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(helperDirectory);
        string helperScript = Path.Combine(helperDirectory, "Apply-Browser-Update.ps1");
        File.Copy(sourceScript, helperScript, overwrite: false);

        string powershell = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            "WindowsPowerShell", "v1.0", "powershell.exe");
        if (!File.Exists(powershell)) powershell = "powershell.exe";

        var start = new ProcessStartInfo(powershell)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = helperDirectory
        };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-ExecutionPolicy");
        start.ArgumentList.Add("Bypass");
        start.ArgumentList.Add("-File");
        start.ArgumentList.Add(helperScript);
        foreach (string arg in arguments) start.ArgumentList.Add(arg);

        try
        {
            using var process = Process.Start(start);
            if (process is null)
                throw new InvalidOperationException("Güncelleme yardımcı işlemi başlatılamadı.");
        }
        catch
        {
            try { Directory.Delete(helperDirectory, true); } catch { }
            throw;
        }
    }

    private static bool IsValidTag(string tag) => VersionPattern.IsMatch(tag);

    private static int CompareVersions(string left, string right)
    {
        var l = ParseVersion(left);
        var r = ParseVersion(right);
        return l.CompareTo(r);
    }

    private static (int Major, int Minor, int Patch, int Beta) ParseVersion(string value)
    {
        var match = VersionPattern.Match(value);
        if (!match.Success) return (0, 0, 0, 0);
        return (
            int.Parse(match.Groups["major"].Value),
            int.Parse(match.Groups["minor"].Value),
            int.Parse(match.Groups["patch"].Value),
            int.Parse(match.Groups["beta"].Value));
    }

    private static string GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";

    private static bool GetBool(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
