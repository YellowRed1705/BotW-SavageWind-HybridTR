using System.Text;
using BotW.SavageWind.HybridTR.Setup;
using Xunit;

namespace BotW.SavageWind.HybridTR.Setup.Tests;

public sealed class RestoreModListTests
{
    [Fact]
    public void RestorePreviousModList_RestoresTheCompleteSnapshotByteForByte()
    {
        string root = CreateTempDirectory();
        try
        {
            string backupRoot = Path.Combine(root, "backup");
            Directory.CreateDirectory(backupRoot);
            string gameModsTxt = Path.Combine(root, "mods.txt");
            string backupModsTxt = Path.Combine(backupRoot, "mods.txt");

            byte[] original = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(
                "# User configuration\r\n" +
                "0 ExistingGameplayMod\r\n" +
                "\r\n" +
                "1 BotW-Turkce-Yama\r\n" +
                "0 AnotherMod\r\n" +
                "1 ExistingVisualMod\r\n");
            File.WriteAllBytes(backupModsTxt, original);
            File.WriteAllText(gameModsTxt, "1 BotW-Hybrid-Localization\n1 BotW-Turkce-Yama\n");

            InstallerEngine.RestorePreviousModList(gameModsTxt, backupRoot, modsTxtExisted: true);

            Assert.Equal(original, File.ReadAllBytes(gameModsTxt));
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    [Fact]
    public void RestorePreviousModList_RemovesGeneratedFileWhenNoPriorSnapshotExisted()
    {
        string root = CreateTempDirectory();
        try
        {
            string backupRoot = Path.Combine(root, "backup");
            Directory.CreateDirectory(backupRoot);
            string gameModsTxt = Path.Combine(root, "mods.txt");
            File.WriteAllText(gameModsTxt, "1 BotW-Hybrid-Localization\n1 BotW-Turkce-Yama\n");

            InstallerEngine.RestorePreviousModList(gameModsTxt, backupRoot, modsTxtExisted: false);

            Assert.False(File.Exists(gameModsTxt));
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    [Fact]
    public void RestorePreviousModList_LeavesCurrentFileUntouchedWhenSnapshotIsMissing()
    {
        string root = CreateTempDirectory();
        try
        {
            string backupRoot = Path.Combine(root, "backup");
            Directory.CreateDirectory(backupRoot);
            string gameModsTxt = Path.Combine(root, "mods.txt");
            byte[] current = Encoding.UTF8.GetBytes("1 BotW-Hybrid-Localization\r\n1 BotW-Turkce-Yama\r\n");
            File.WriteAllBytes(gameModsTxt, current);

            Assert.Throws<FileNotFoundException>(() =>
                InstallerEngine.RestorePreviousModList(gameModsTxt, backupRoot, modsTxtExisted: true));

            Assert.Equal(current, File.ReadAllBytes(gameModsTxt));
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "HybridTR-Installer-Tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTempDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
        catch
        {
            // A test cleanup failure must not hide the assertion result.
        }
    }
}
