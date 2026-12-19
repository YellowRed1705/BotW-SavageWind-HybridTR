using BotW.SavageWind.HybridTR.Setup;
using Xunit;

namespace BotW.SavageWind.HybridTR.Setup.Tests;

public sealed class BackupAvailabilityTests
{
    [Fact]
    public void IsSafeBackupRoot_AllowsAValidBackupEvenWhenModFoldersAreMissing()
    {
        string gameRoot = CreateTempDirectory();
        try
        {
            string backup = Path.Combine(gameRoot, "backups", "BotW-SavageWind-HybridTR", "install-1");
            Directory.CreateDirectory(backup);
            File.WriteAllText(Path.Combine(backup, "backup-manifest.json"), "{}");

            // No live mods directory is created: an interrupted install must still be recoverable.
            Assert.True(InstallerEngine.IsSafeBackupRoot(gameRoot, backup));
        }
        finally { DeleteTempDirectory(gameRoot); }
    }

    [Fact]
    public void IsSafeBackupRoot_RejectsBackupOutsideTheSelectedGame()
    {
        string gameRoot = CreateTempDirectory();
        string outsideRoot = CreateTempDirectory();
        try
        {
            string backup = Path.Combine(outsideRoot, "backup");
            Directory.CreateDirectory(backup);
            File.WriteAllText(Path.Combine(backup, "backup-manifest.json"), "{}");

            Assert.False(InstallerEngine.IsSafeBackupRoot(gameRoot, backup));
        }
        finally
        {
            DeleteTempDirectory(gameRoot);
            DeleteTempDirectory(outsideRoot);
        }
    }

    [Fact]
    public void IsSafeBackupRoot_RequiresBackupManifest()
    {
        string gameRoot = CreateTempDirectory();
        try
        {
            string backup = Path.Combine(gameRoot, "backups", "BotW-SavageWind-HybridTR", "install-1");
            Directory.CreateDirectory(backup);

            Assert.False(InstallerEngine.IsSafeBackupRoot(gameRoot, backup));
        }
        finally { DeleteTempDirectory(gameRoot); }
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "HybridTR-BackupAvailability-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTempDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); } catch { }
    }
}
