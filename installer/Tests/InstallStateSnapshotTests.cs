using System.Text;
using BotW.SavageWind.HybridTR.Setup;
using Xunit;

namespace BotW.SavageWind.HybridTR.Setup.Tests;

public sealed class InstallStateSnapshotTests
{
    [Fact]
    public void RestoreInstallStateSnapshot_ReplacesExistingStateWithVerifiedBackup()
    {
        string root = CreateTempDirectory();
        try
        {
            string statePath = Path.Combine(root, "install-state.json");
            string backupPath = Path.Combine(root, "install-state.previous.json");
            byte[] current = Encoding.UTF8.GetBytes("{\"GameRoot\":\"old\"}");
            byte[] previous = Encoding.UTF8.GetBytes("{\"GameRoot\":\"previous\",\"BackupRoot\":\"backup\"}");
            File.WriteAllBytes(statePath, current);
            File.WriteAllBytes(backupPath, previous);

            InstallerEngine.RestoreInstallStateSnapshot(statePath, backupPath);

            Assert.Equal(previous, File.ReadAllBytes(statePath));
            Assert.False(Directory.EnumerateFiles(root, "*.restore-*").Any());
        }
        finally { DeleteTempDirectory(root); }
    }

    [Fact]
    public void RestoreInstallStateSnapshot_LeavesStateUntouchedWhenBackupIsMissing()
    {
        string root = CreateTempDirectory();
        try
        {
            string statePath = Path.Combine(root, "install-state.json");
            string backupPath = Path.Combine(root, "missing-previous.json");
            byte[] current = Encoding.UTF8.GetBytes("current-state");
            File.WriteAllBytes(statePath, current);

            Assert.Throws<FileNotFoundException>(() =>
                InstallerEngine.RestoreInstallStateSnapshot(statePath, backupPath));

            Assert.Equal(current, File.ReadAllBytes(statePath));
        }
        finally { DeleteTempDirectory(root); }
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "HybridTR-StateSnapshot-Tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTempDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); } catch { }
    }
}
