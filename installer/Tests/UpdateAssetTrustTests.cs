using BotW.SavageWind.HybridTR.Setup;
using Xunit;

namespace BotW.SavageWind.HybridTR.Setup.Tests;

public sealed class UpdateAssetTrustTests
{
    [Theory]
    [InlineData("https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v0.1.0-beta.6/BotW-SavageWind-HybridTR-Setup.exe")]
    [InlineData("https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v0.1.0-beta.6/SHA256.txt")]
    public void TrustedProjectReleaseAssets_AreAccepted(string url)
    {
        Assert.True(UpdateService.IsTrustedReleaseAssetUrl(url));
    }

    [Theory]
    [InlineData("https://github.com/attacker/other/releases/download/v1.0.0/BotW-SavageWind-HybridTR-Setup.exe")]
    [InlineData("https://github.com/YellowRed1705/OtherProject/releases/download/v1.0.0/BotW-SavageWind-HybridTR-Setup.exe")]
    [InlineData("https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/issues/1")]
    [InlineData("http://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v1.0.0/SHA256.txt")]
    [InlineData("https://github.com.evil.example/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v1.0.0/SHA256.txt")]
    [InlineData("https://user@github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v1.0.0/SHA256.txt")]
    [InlineData("https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v1.0.0/not-the-installer.exe")]
    [InlineData("https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v1.0.0/SHA256.txt?redirect=example")]
    public void NonCanonicalOrUnexpectedUrls_AreRejected(string url)
    {
        Assert.False(UpdateService.IsTrustedReleaseAssetUrl(url));
    }

    [Theory]
    [InlineData("https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v0.1.0-beta.6/nested/BotW-SavageWind-HybridTR-Setup.exe")]
    [InlineData("https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/latest/BotW-SavageWind-HybridTR-Setup.exe")]
    [InlineData("https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/download/v0.1.0-beta.6/SHA256.txt/extra")]
    public void NestedOrNonBetaReleaseRoutes_AreRejected(string url)
    {
        Assert.False(UpdateService.IsTrustedReleaseAssetUrl(url));
    }
}
