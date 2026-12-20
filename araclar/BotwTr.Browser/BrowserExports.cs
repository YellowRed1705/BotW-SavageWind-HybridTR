using System.Runtime.InteropServices.JavaScript;
using BotwTr;

namespace BotwTr.Browser;

public static partial class BrowserExports
{
    [JSExport]
    public static string GetVersion() => "0.1.0-online-preview.1";

    [JSExport]
    public static string InspectPack(string packBase64) => BrowserCompiler.InspectPackBase64(packBase64);

    [JSExport]
    public static string[] FilterHybridProfile(string[] relativePaths, string[] sourceJson) =>
        BrowserCompiler.FilterHybridProfile(relativePaths, sourceJson);

    [JSExport]
    public static string BuildPack(
        string packBase64,
        string[] translationJson,
        string rstbBase64,
        string packFileName,
        bool ignoreMissing) =>
        BrowserCompiler.BuildPackBase64(packBase64, translationJson, rstbBase64, packFileName, ignoreMissing);
}
