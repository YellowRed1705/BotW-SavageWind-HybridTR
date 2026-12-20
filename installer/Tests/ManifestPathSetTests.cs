using BotW.SavageWind.HybridTR.Setup;
using Xunit;

namespace BotW.SavageWind.HybridTR.Setup.Tests;

public sealed class ManifestPathSetTests
{
    [Fact]
    public void ValidateManifestPathSet_AcceptsAnExactSetRegardlessOfSlashStyle()
    {
        InstallerEngine.ValidateManifestPathSet(
            new[] { "ActorType\\CookResult.json", "StaticMsg/CookEffect.json" },
            new[] { "ActorType/CookResult.json", "StaticMsg\\CookEffect.json" },
            "Test");
    }

    [Fact]
    public void ValidateManifestPathSet_RejectsDuplicateManifestEntries()
    {
        Assert.Throws<InvalidDataException>(() =>
            InstallerEngine.ValidateManifestPathSet(
                new[] { "ActorType/CookResult.json", "ActorType\\CookResult.json" },
                new[] { "ActorType/CookResult.json", "StaticMsg/CookEffect.json" },
                "Test"));
    }

    [Fact]
    public void ValidateManifestPathSet_RejectsMissingOrUnexpectedFiles()
    {
        Assert.Throws<InvalidDataException>(() =>
            InstallerEngine.ValidateManifestPathSet(
                new[] { "ActorType/CookResult.json", "StaticMsg/CookEffect.json" },
                new[] { "ActorType/CookResult.json", "StaticMsg/Other.json" },
                "Test"));
    }
}
