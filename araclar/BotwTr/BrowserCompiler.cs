using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace BotwTr;

/// <summary>
/// Browser-safe, in-memory entry points for the existing BOTW pack compiler.
/// No Windows APIs, disk paths, process launches, or registry access are used here.
/// </summary>
public static class BrowserCompiler
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    private static readonly Regex TagRx = new(@"\{\{[^{}]*\}\}", RegexOptions.Compiled);
    private static readonly string[] Categories =
    {
        "ActorType", "DemoMsg", "EventFlowMsg", "LayoutMsg",
        "QuestMsg", "ShoutMsg", "StaticMsg", "Tips"
    };
    private static readonly string[] StaticExpected =
    {
        "ChannelSelect", "CookEffect", "DemoActorSubText", "Dungeon", "ErrorMessage",
        "GetDemoOther", "HardMode", "LocationMarker", "Reference", "SpecialStatus", "StaffRoll"
    };

    public static string InspectPackBase64(string packBase64)
    {
        byte[] bytes = Convert.FromBase64String(packBase64);
        if (bytes.Length < 0x20) throw new InvalidDataException("Oyun paketi beklenenden küçük.");
        Sarc pack = Sarc.Parse(bytes);
        string messageName = FindMessageName(pack);
        Sarc messages = Sarc.Parse(pack.Get(messageName));
        var msbtFiles = messages.Files.Where(x => x.Name.EndsWith(".msbt", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (msbtFiles.Length == 0) throw new InvalidDataException("Paket içinde MSBT metin dosyası bulunamadı.");
        int textCount = 0;
        foreach (var file in msbtFiles) textCount += Msbt.Parse(messages.Get(file.Name)).Texts.Count;
        return JsonSerializer.Serialize(new
        {
            valid = true,
            packBytes = bytes.Length,
            sarcEntries = pack.Files.Count,
            messageArchive = messageName,
            msbtFiles = msbtFiles.Length,
            textEntries = textCount
        }, Json);
    }

    /// <summary>
    /// Compiles one regional Bootup pack using in-memory JSON text files and updates
    /// the supplied ResourceSizeTable. Input and output byte payloads use base64 at
    /// the JavaScript boundary to avoid large arrays of boxed JS numbers.
    /// </summary>
    public static string BuildPackBase64(
        string packBase64,
        string[] translationJson,
        string rstbBase64,
        string packFileName,
        bool ignoreMissing)
    {
        ArgumentNullException.ThrowIfNull(translationJson);
        if (string.IsNullOrWhiteSpace(packFileName) ||
            !string.Equals(Path.GetFileName(packFileName), packFileName, StringComparison.Ordinal))
            throw new InvalidDataException("Oyun paketi dosya adı geçersiz.");

        byte[] packBytes = Convert.FromBase64String(packBase64);
        Sarc pack = Sarc.Parse(packBytes);
        string messageName = FindMessageName(pack);
        byte[] messageBytes = pack.Get(messageName);
        Sarc inner = Sarc.Parse(messageBytes);

        int changedFiles = 0, changedTexts = 0, reordered = 0, skippedFiles = 0, skippedLabels = 0;
        int errors = 0;
        var replacements = new Dictionary<string, byte[]>();

        foreach (string jsonText in translationJson)
        {
            if (string.IsNullOrWhiteSpace(jsonText)) continue;
            MsgFileJ item = JsonSerializer.Deserialize<MsgFileJ>(jsonText, Json)
                ?? throw new InvalidDataException("Çeviri JSON dosyası okunamadı.");
            if (string.IsNullOrWhiteSpace(item.File)) throw new InvalidDataException("Çeviri JSON dosyasında oyun dosyası yolu yok.");

            if (!inner.Files.Any(x => x.Name == item.File))
            {
                if (!ignoreMissing)
                    throw new InvalidDataException($"Oyun paketinde kaynak dosya bulunamadı: {item.File}");
                skippedFiles++;
                continue;
            }

            Msbt message = Msbt.Parse(inner.Get(item.File));
            List<string> texts = message.Texts.ToList();
            var byLabel = Enumerable.Range(0, message.Labels.Count).ToDictionary(i => message.Labels[i]);
            int changed = 0;

            foreach (EntryJ entry in item.Entries)
            {
                if (string.IsNullOrEmpty(entry.Tr)) continue;
                if (!byLabel.TryGetValue(entry.Label, out int index))
                {
                    if (!ignoreMissing)
                        throw new InvalidDataException($"Oyun paketinde kaynak etiketi bulunamadı: {item.File} [{entry.Label}]");
                    skippedLabels++;
                    continue;
                }

                string source = message.Texts[index];
                if (ignoreMissing && string.IsNullOrEmpty(entry.En) && !string.IsNullOrEmpty(source))
                {
                    skippedLabels++;
                    continue;
                }

                List<string> sourceTags = Tags(source);
                List<string> targetTags = Tags(entry.Tr);
                if (!sourceTags.OrderBy(x => x, StringComparer.Ordinal)
                    .SequenceEqual(targetTags.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal))
                {
                    errors++;
                    continue;
                }

                if (!sourceTags.SequenceEqual(targetTags)) reordered++;
                string withoutTags = TagRx.Replace(entry.Tr, "");
                if (withoutTags.Contains("{{", StringComparison.Ordinal) || withoutTags.Contains("}}", StringComparison.Ordinal))
                {
                    errors++;
                    continue;
                }

                texts[index] = entry.Tr;
                changed++;
            }

            if (changed > 0)
            {
                replacements[item.File] = message.Build(texts);
                changedFiles++;
                changedTexts += changed;
            }
        }

        if (errors > 0)
            throw new InvalidDataException($"Kontrol etiketi doğrulaması başarısız: {errors} kayıt. Hiçbir çıktı kuruluma gönderilmedi.");

        byte[] innerNew = inner.Build(replacements);
        byte[] compressedMessages = Yaz0.Compress(innerNew, messageBytes);
        byte[] packNew = pack.Build(new Dictionary<string, byte[]> { [messageName] = compressedMessages });

        Sarc reopenedOuter = Sarc.Parse(packNew);
        Sarc reopenedInner = Sarc.Parse(reopenedOuter.Get(messageName));
        if (!B.Same(reopenedInner.Raw, innerNew))
            throw new InvalidDataException("Derlenen metin paketi yeniden açma doğrulamasını geçemedi.");

        byte[] rstbNew = Array.Empty<byte>();
        if (!string.IsNullOrWhiteSpace(rstbBase64))
        {
            byte[] rstbBytes = Convert.FromBase64String(rstbBase64);
            Rstb rstb = Rstb.Load(rstbBytes);
            string messageResource = messageName.Replace(".ssarc", ".sarc", StringComparison.Ordinal);
            string packResource = "Pack/" + packFileName;
            var growth = new[]
            {
                (name: messageResource, delta: innerNew.Length - (long)inner.Raw.Length),
                (name: packResource, delta: packNew.Length - (long)packBytes.Length)
            };

            foreach (var (name, delta) in growth)
            {
                uint? current = rstb.Get(name);
                if (current is null || delta <= 0) continue;
                uint next = checked((uint)(current.Value + B.AlignUp(delta, 32) + 0x1000));
                rstb.Set(name, next);
            }

            rstbNew = rstb.Save();
            if (!B.Same(Yaz0.Decompress(rstbNew), rstb.Data))
                throw new InvalidDataException("ResourceSizeTable yeniden açma doğrulamasını geçemedi.");
        }

        return JsonSerializer.Serialize(new
        {
            success = true,
            packBase64 = Convert.ToBase64String(packNew),
            rstbBase64 = rstbNew.Length == 0 ? "" : Convert.ToBase64String(rstbNew),
            changedFiles,
            changedTexts,
            reorderedTags = reordered,
            skippedFiles,
            skippedLabels,
            inputBytes = packBytes.Length,
            outputBytes = packNew.Length
        }, Json);
    }

    /// <summary>
    /// Applies the same 1,060-file approved English/Turkish hybrid rules used by
    /// the Windows installer. Paths are relative to HybridSource/metin/tr.
    /// </summary>
    public static string[] FilterHybridProfile(string[] relativePaths, string[] sourceJson)
    {
        if (relativePaths.Length != sourceJson.Length)
            throw new InvalidDataException("Hibrit kaynak dosya ve yol sayıları eşleşmiyor.");
        if (relativePaths.Length != 1060)
            throw new InvalidDataException($"Hibrit kaynak JSON sayısı beklenen 1.060 değil: {relativePaths.Length}.");

        var turkishExact = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["LayoutMsg/DLCWindow_00"] = new(new[] { "0021", "0024", "0027", "0028", "0002", "0005", "0008", "0011", "0014", "0017", "0020", "0023", "0026", "0029" }, StringComparer.Ordinal),
            ["LayoutMsg/PauseMenu_00"] = new(new[] { "0063" }.Concat(Enumerable.Range(100, 23).Select(x => x.ToString("D4"))), StringComparer.Ordinal),
            ["QuestMsg/QL_DarkWoods"] = new(new[] { "QL_DarkWoods_Name" }, StringComparer.Ordinal),
            ["QuestMsg/QL_BalladOfHeroes"] = new(new[] { "QL_BalladOfHeroes_Name" }, StringComparer.Ordinal),
            ["StaticMsg/SpecialStatus"] = new(new[] { "Cb_MasterSwordPowUp_Name" }, StringComparer.Ordinal)
        };
        var englishWholeFiles = new HashSet<string>(new[]
        {
            "StaticMsg/ChannelSelect", "StaticMsg/DemoActorSubText", "StaticMsg/Dungeon",
            "StaticMsg/ErrorMessage", "StaticMsg/GetDemoOther", "StaticMsg/HardMode",
            "StaticMsg/LocationMarker", "StaticMsg/Reference"
        }, StringComparer.Ordinal);
        var turkishWholeFiles = new HashSet<string>(new[] { "StaticMsg/StaffRoll" }, StringComparer.Ordinal);
        var englishWholeCategories = new HashSet<string>(new[] { "LayoutMsg" }, StringComparer.Ordinal);
        var englishSuffix = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["ActorType"] = new[] { "_Name", "_Spec", "_BaseName" },
            ["QuestMsg"] = new[] { "_Name", "_Title", "_ShortName" }
        };
        var englishFileSuffix = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["StaticMsg/CookEffect"] = new[] { "_Name", "_Name_Masculine", "_Name_Feminine", "_Name_Neuter", "_Name_Plural" },
            ["StaticMsg/SpecialStatus"] = new[] { "_Name" }
        };

        var staticFiles = new SortedSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < relativePaths.Length; i++)
        {
            string path = NormalizePath(relativePaths[i]);
            string[] parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || !Categories.Contains(parts[0], StringComparer.Ordinal) ||
                !parts[1].EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Hibrit kaynak yolu beklenen kategori/dosya biçiminde değil: " + path);
            if (parts[0] == "StaticMsg") staticFiles.Add(Path.GetFileNameWithoutExtension(parts[1]));
        }

        if (!staticFiles.SequenceEqual(StaticExpected.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal))
            throw new InvalidDataException("StaticMsg kaynak dosya listesi değişmiş.");

        var output = new string[sourceJson.Length];
        for (int i = 0; i < sourceJson.Length; i++)
        {
            string[] parts = NormalizePath(relativePaths[i]).Split('/');
            string category = parts[0];
            string key = category + "/" + Path.GetFileNameWithoutExtension(parts[1]);
            JsonNode node = JsonNode.Parse(sourceJson[i]) ?? throw new InvalidDataException("JSON okunamadı: " + relativePaths[i]);
            JsonArray entries = node["entries"]?.AsArray() ?? throw new InvalidDataException("entries alanı yok: " + relativePaths[i]);

            foreach (JsonNode? entry in entries)
            {
                if (entry is not JsonObject obj || obj["tr"] is null || obj["tr"]!.GetValueKind() != System.Text.Json.JsonValueKind.String)
                    continue;

                string label = obj["label"]?.GetValue<string>() ?? "";
                bool keepTurkish = turkishExact.TryGetValue(key, out var exact) && exact.Contains(label);
                if (!keepTurkish && key == "StaticMsg/Dungeon" && label.EndsWith("_sub", StringComparison.Ordinal))
                    keepTurkish = true;
                if (!keepTurkish && turkishWholeFiles.Contains(key)) keepTurkish = true;

                bool englishRule = false;
                if (!keepTurkish)
                {
                    if (englishFileSuffix.TryGetValue(key, out var fileSuffix) && fileSuffix.Any(x => label.EndsWith(x, StringComparison.Ordinal))) englishRule = true;
                    else if (englishSuffix.TryGetValue(category, out var suffix) && suffix.Any(x => label.EndsWith(x, StringComparison.Ordinal))) englishRule = true;
                    else if (englishWholeFiles.Contains(key)) englishRule = true;
                    else if (englishWholeCategories.Contains(category)) englishRule = true;
                }

                if (englishRule)
                {
                    JsonNode? sourceEnglish = obj["en"]?.DeepClone();
                    if (sourceEnglish is null || sourceEnglish.GetValueKind() != System.Text.Json.JsonValueKind.String)
                        throw new InvalidDataException($"İngilizce kaynak metni bulunamadı: {key} / {label}");
                    obj["tr"] = sourceEnglish;
                }
            }

            output[i] = node.ToJsonString(Json);
        }

        ValidateCookingProfile(relativePaths, sourceJson);
        if (turkishExact.Values.Sum(x => x.Count) != 41)
            throw new InvalidDataException("Hibrit profilin onaylı Türkçe istisna sayısı 41 değil.");

        return output;
    }

    private static void ValidateCookingProfile(string[] paths, string[] json)
    {
        int resultIndex = Array.FindIndex(paths, x => NormalizePath(x).Equals("ActorType/CookResult.json", StringComparison.Ordinal));
        int effectIndex = Array.FindIndex(paths, x => NormalizePath(x).Equals("StaticMsg/CookEffect.json", StringComparison.Ordinal));
        if (resultIndex < 0 || effectIndex < 0)
            throw new InvalidDataException("CookResult/CookEffect kaynak dosyaları bulunamadı.");

        using var result = JsonDocument.Parse(json[resultIndex]);
        JsonElement[] rows = result.RootElement.GetProperty("entries").EnumerateArray().ToArray();
        int baseCount = rows.Count(x => (x.GetProperty("label").GetString() ?? "").EndsWith("_BaseName", StringComparison.Ordinal));
        int nameCount = rows.Count(x => (x.GetProperty("label").GetString() ?? "").EndsWith("_Name", StringComparison.Ordinal));
        int descCount = rows.Count(x => (x.GetProperty("label").GetString() ?? "").EndsWith("_Desc", StringComparison.Ordinal));
        if (baseCount != 119 || nameCount != 119 || descCount != 119)
            throw new InvalidDataException("CookResult profili 119/119/119 değil.");

        using var effect = JsonDocument.Parse(json[effectIndex]);
        string[] suffixes = { "_Name", "_Name_Masculine", "_Name_Feminine", "_Name_Neuter", "_Name_Plural" };
        foreach (string suffix in suffixes)
        {
            var matching = effect.RootElement.GetProperty("entries").EnumerateArray()
                .Where(x => (x.GetProperty("label").GetString() ?? "").EndsWith(suffix, StringComparison.Ordinal)).ToArray();
            if (matching.Length != 11 || matching.Any(x =>
                string.IsNullOrWhiteSpace(x.GetProperty("en").GetString()) ||
                string.IsNullOrWhiteSpace(x.GetProperty("tr").GetString())))
                throw new InvalidDataException("CookEffect profili doğrulanamadı: " + suffix);
        }
    }

    private static string FindMessageName(Sarc pack) =>
        pack.Files.Select(file => file.Name)
            .First(name => name.StartsWith("Message/Msg_", StringComparison.Ordinal) && name.EndsWith(".product.ssarc", StringComparison.Ordinal));

    private static List<string> Tags(string value) => TagRx.Matches(value).Select(match => match.Value).ToList();

    private static string NormalizePath(string path) => path.Replace('\\', '/').TrimStart('/');
}
