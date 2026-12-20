using BotW.SavageWind.HybridTR.Setup;
using Xunit;

namespace BotW.SavageWind.HybridTR.Setup.Tests;

public sealed class InstallStatePathTests
{
    [Fact]
    public void StatePath_UsesDifferentFilesForDifferentGameFolders()
    {
        string first = Path.Combine(Path.GetTempPath(), "HybridTR-Game-One");
        string second = Path.Combine(Path.GetTempPath(), "HybridTR-Game-Two");

        string firstState = InstallerEngine.StatePath(first);
        string secondState = InstallerEngine.StatePath(second);

        Assert.NotEqual(firstState, secondState);
        Assert.EndsWith(".json", firstState, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(Path.Combine("BotW-SavageWind-HybridTR", "Installs"), firstState, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void StatePath_IsStableAcrossWindowsPathCasing()
    {
        string path = Path.Combine(Path.GetTempPath(), "HybridTR-Case-Test");
        string differentlyCased = path.ToUpperInvariant();

        Assert.Equal(InstallerEngine.StatePath(path), InstallerEngine.StatePath(differentlyCased));
    }
}
