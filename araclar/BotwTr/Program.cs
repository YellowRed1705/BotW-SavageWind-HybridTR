// BotwTr - BOTW 1.9.0 (Savage Wind) Turkce yama araci
//   roundtrip <Bootup_XXxx.pack>                         kayipsizlik testi
//   extract   <Bootup_XXxx.pack> <cikis_klasoru>          metinleri JSON olarak cikar
//   build     <Bootup_XXxx.pack> <tr_klasoru> <yama_klasoru> [--rstb <ResourceSizeTable>] [--font <yeni_font> <orijinal_font>] [--ignore-missing]
//   fontcheck <Font_XX.sbfarc> [karakterler]             yazi tipinde karakter var mi
//   mergefont <orijinal_font> <tr_font> <cikis_font>     1.9.0 hibrit Turkce font uret
//   qa        <en_dir> <tr_dir> [--glossary g] [--font f] ceviriyi etiket/font/sozluk acisindan denetle
//   status    <en_dir> <tr_dir>                          kategori ve faz bazinda ilerleme durumu
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace BotwTr;

sealed class EntryJ
{
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("en")] public string En { get; set; } = "";
    [JsonPropertyName("tr")][JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Tr { get; set; }
}

sealed class MsgFileJ
{
    [JsonPropertyName("file")] public string File { get; set; } = "";
    [JsonPropertyName("entries")] public List<EntryJ> Entries { get; set; } = new();
}

sealed class GlossaryEnforceJ
{
    [JsonPropertyName("en")] public string En { get; set; } = "";
    [JsonPropertyName("tr_stem")] public string TrStem { get; set; } = "";
}

sealed class GlossaryBannedJ
{
    [JsonPropertyName("pattern")] public string Pattern { get; set; } = "";
    [JsonPropertyName("reason")] public string Reason { get; set; } = "";
}

sealed class GlossaryJ
{
    [JsonPropertyName("enforce")] public List<GlossaryEnforceJ> Enforce { get; set; } = new();
    [JsonPropertyName("banned_patterns")] public List<GlossaryBannedJ> BannedPatterns { get; set; } = new();
}

static class Program
{
    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    static readonly Regex TagRx = new(@"\{\{[^{}]*\}\}", RegexOptions.Compiled);

    static int Main(string[] a)
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            return a.Length == 0 ? Usage() : a[0] switch
            {
                "roundtrip" => RoundTrip(a[1]),
                "extract" => Extract(a[1], a[2]),
                "build" => Build(a),
                "fontcheck" => FontCheck(a[1], a.Length > 2 ? a[2] : "çÇğĞıİöÖşŞüÜ"),
                "fontinfo" => FontInfo(a[1]),
                "mergefont" => MergeFont(a[1], a[2], a[3]),
                "charset" => Charset(a[1], a[2], a.Length > 3 ? a[3] : "Normal_00.bffnt"),
                "qa" => Qa(a),
                "status" => Status(a[1], a[2]),
                "packdump" => PackDump(a[1], a[2], a[3], a.Length > 4 ? int.Parse(a[4]) : 500, a.Length > 5 ? a[5] : null),
                "packapply" => PackApply(a),
                _ => Usage(),
            };
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("HATA: " + e.Message);
            return 2;
        }
    }

    static int Usage()
    {
        Console.WriteLine("BotwTr roundtrip|extract|build|mergefont|fontcheck|fontinfo|charset|qa|status ... (Program.cs basina bakin)");
        return 1;
    }

    static string MsgName(Sarc pack) =>
        pack.Files.Select(f => f.Name).First(n => n.StartsWith("Message/Msg_") && n.EndsWith(".product.ssarc"));

    // ---------------------------------------------------------------- roundtrip
    static int RoundTrip(string packPath)
    {
        var packBytes = File.ReadAllBytes(packPath);
        var pack = Sarc.Parse(packBytes);
        bool ok = true;

        var packRe = pack.Build(new Dictionary<string, byte[]>());
        Console.WriteLine($"[1] Dis paket (SARC) degistirmeden yeniden kuruldu: {(B.Same(packRe, pack.Raw) ? "AYNI" : "FARKLI")}  ({pack.Files.Count} dosya)");
        ok &= B.Same(packRe, pack.Raw);

        string msgName = MsgName(pack);
        var ssarc = pack.Get(msgName);
        var inner = Sarc.Parse(ssarc);
        Console.WriteLine($"    {msgName}: Yaz0 {ssarc.Length:N0} B -> SARC {inner.Raw.Length:N0} B, {inner.Files.Count} dosya");

        int msbtSame = 0, msbtDiff = 0, trailing = 0, texts = 0;
        var rebuilt = new Dictionary<string, byte[]>();
        foreach (var f in inner.Files.Where(f => f.Name.EndsWith(".msbt")))
        {
            var raw = inner.Get(f.Name);
            var m = Msbt.Parse(raw);
            texts += m.Texts.Count;
            trailing += m.TrailingBytes.Count(t => t != 0);
            var re = m.Build(m.Texts);
            if (B.Same(re, raw)) msbtSame++;
            else { msbtDiff++; if (msbtDiff <= 5) Console.WriteLine($"    FARK: {f.Name} ({raw.Length} -> {re.Length})"); }
            rebuilt[f.Name] = re;
        }
        Console.WriteLine($"[2] MSBT metin->bayt geri donusumu: {msbtSame} ayni, {msbtDiff} farkli, {texts:N0} metin, {trailing} metinde sonlandirici sonrasi bayt");
        ok &= msbtDiff == 0 && trailing == 0;

        var innerRe = inner.Build(rebuilt);
        bool innerSame = B.Same(innerRe, inner.Raw);
        Console.WriteLine($"[3] Ic arsiv (Msg SARC) yeniden kuruldu: {(innerSame ? "AYNI" : "FARKLI")}");
        ok &= innerSame;

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var z = Yaz0.Compress(innerRe, ssarc);
        var back = Yaz0.Decompress(z);
        bool zOk = B.Same(back, innerRe);
        Console.WriteLine($"[4] Yaz0 sikistir/ac: {(zOk ? "AYNI" : "FARKLI")}  orijinal {ssarc.Length:N0} B, bizim {z.Length:N0} B ({sw.ElapsedMilliseconds} ms)");
        ok &= zOk;

        var packNew = pack.Build(new Dictionary<string, byte[]> { [msgName] = z });
        var pack2 = Sarc.Parse(packNew);
        var inner2 = Sarc.Parse(pack2.Get(msgName));
        bool fullOk = B.Same(inner2.Raw, inner.Raw) && pack2.Files.Where(f => f.Name != msgName).All(f => B.Same(pack2.Get(f.Name), pack.Get(f.Name)));
        Console.WriteLine($"[5] Tam paket yeniden acildi, tum icerik orijinalle: {(fullOk ? "AYNI" : "FARKLI")}  (paket {packBytes.Length:N0} -> {packNew.Length:N0} B)");
        ok &= fullOk;

        Console.WriteLine(ok ? "SONUC: KAYIPSIZ (tum testler gecti)" : "SONUC: SORUN VAR");
        return ok ? 0 : 1;
    }

    // ---------------------------------------------------------------- extract
    static int Extract(string packPath, string outDir)
    {
        var pack = Sarc.Parse(File.ReadAllBytes(packPath));
        var inner = Sarc.Parse(pack.Get(MsgName(pack)));
        var tagStats = new Dictionary<string, (int count, string example)>();
        int files = 0, entries = 0;
        foreach (var f in inner.Files.Where(f => f.Name.EndsWith(".msbt")).OrderBy(f => f.Name))
        {
            var m = Msbt.Parse(inner.Get(f.Name));
            var j = new MsgFileJ { File = f.Name };
            for (int i = 0; i < m.Texts.Count; i++)
            {
                j.Entries.Add(new EntryJ { Label = m.Labels[i], En = m.Texts[i] });
                foreach (Match t in TagRx.Matches(m.Texts[i]))
                {
                    string kind = Regex.Replace(t.Value, @"^\{\{(/?\d+:\d+).*$", "$1");
                    tagStats[kind] = tagStats.TryGetValue(kind, out var v) ? (v.count + 1, v.example) : (1, $"{f.Name} [{m.Labels[i]}] {Short(m.Texts[i])}");
                }
            }
            var path = Path.Combine(outDir, f.Name[..^5] + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(j, Json), new UTF8Encoding(false));
            files++;
            entries += m.Texts.Count;
        }
        var sb = new StringBuilder("# Etiket turleri (grup:tur), adet, ornek\n");
        foreach (var kv in tagStats.OrderByDescending(k => k.Value.count))
            sb.Append($"{kv.Key}\t{kv.Value.count}\t{kv.Value.example}\n");
        File.WriteAllText(Path.Combine(outDir, "_etiketler.tsv"), sb.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"{files} dosya, {entries:N0} metin -> {outDir}  ({tagStats.Count} etiket turu, _etiketler.tsv)");
        return 0;
    }

    static string Short(string s) { s = s.Replace("\n", " / "); return s.Length > 90 ? s[..90] + "..." : s; }

    static List<string> Tags(string s) => TagRx.Matches(s).Select(m => m.Value).ToList();

    // ---------------------------------------------------------------- build
    static int Build(string[] a)
    {
        string packPath = a[1], trDir = a[2], outRoot = a[3];
        string? rstbPath = null, fontNew = null, fontOrig = null;
        bool ignoreMissing = false;
        for (int i = 4; i < a.Length; i++)
        {
            if (a[i] == "--rstb") rstbPath = a[++i];
            else if (a[i] == "--font") { fontNew = a[++i]; fontOrig = a[++i]; }
            else if (a[i] == "--ignore-missing") ignoreMissing = true;
        }

        var packBytes = File.ReadAllBytes(packPath);
        var pack = Sarc.Parse(packBytes);
        string msgName = MsgName(pack);
        var ssarc = pack.Get(msgName);
        var inner = Sarc.Parse(ssarc);

        int changedFiles = 0, changedTexts = 0, errors = 0, reordered = 0, skippedFiles = 0, skippedLabels = 0;
        var repl = new Dictionary<string, byte[]>();
        foreach (var trFile in Directory.Exists(trDir) ? Directory.GetFiles(trDir, "*.json", SearchOption.AllDirectories) : Array.Empty<string>())
        {
            if (Path.GetFileName(trFile).StartsWith('_')) continue;
            var j = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(trFile, Encoding.UTF8), Json)!;
            if (!inner.Files.Any(f => f.Name == j.File))
            {
                if (ignoreMissing) { skippedFiles++; continue; }
                Console.WriteLine($"HATA {trFile}: oyunda {j.File} yok"); errors++; continue;
            }
            var m = Msbt.Parse(inner.Get(j.File));
            var texts = m.Texts.ToList();
            var byLabel = Enumerable.Range(0, m.Labels.Count).ToDictionary(i => m.Labels[i]);
            int n = 0;
            foreach (var e in j.Entries)
            {
                if (string.IsNullOrEmpty(e.Tr)) continue;
                if (!byLabel.TryGetValue(e.Label, out int idx))
                {
                    if (ignoreMissing) { skippedLabels++; continue; }
                    Console.WriteLine($"HATA {j.File} [{e.Label}]: etiket oyunda yok"); errors++; continue;
                }
                var src = m.Texts[idx];
                if (ignoreMissing && string.IsNullOrEmpty(e.En) && !string.IsNullOrEmpty(src))
                {
                    skippedLabels++; continue;
                }
                var ts = Tags(src);
                var tt = Tags(e.Tr);
                if (!ts.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(tt.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal))
                {
                    Console.WriteLine($"HATA {j.File} [{e.Label}]: kontrol etiketleri orijinalle ayni degil\n   EN: {string.Join(" ", ts)}\n   TR: {string.Join(" ", tt)}");
                    errors++;
                    continue;
                }
                if (!ts.SequenceEqual(tt)) reordered++;
                if (TagRx.Replace(e.Tr, "").Contains("{{") || TagRx.Replace(e.Tr, "").Contains("}}"))
                {
                    Console.WriteLine($"HATA {j.File} [{e.Label}]: bozuk {{{{ }}}} etiketi"); errors++; continue;
                }
                texts[idx] = e.Tr;
                n++;
            }
            if (n > 0) { repl[j.File] = m.Build(texts); changedFiles++; changedTexts += n; }
        }
        if (errors > 0) { Console.WriteLine($"{errors} hata: yama kurulmadi."); return 1; }

        var innerNew = inner.Build(repl);
        var ssarcNew = Yaz0.Compress(innerNew, ssarc);
        var packNew = pack.Build(new Dictionary<string, byte[]> { [msgName] = ssarcNew });
        // dogrulama: yeniden ac
        var check = Sarc.Parse(Sarc.Parse(packNew).Get(msgName));
        if (!B.Same(check.Raw, innerNew)) throw new Exception("Dogrulama basarisiz: paket yeniden acilinca ayni degil");

        string packRel = "Pack/" + Path.GetFileName(packPath);
        var packOut = Path.Combine(outRoot, packRel);
        Directory.CreateDirectory(Path.GetDirectoryName(packOut)!);
        File.WriteAllBytes(packOut, packNew);
        Console.WriteLine($"{changedTexts} metin / {changedFiles} dosya cevrildi ({reordered} metinde etiket sirasi degisti)");
        if (ignoreMissing && (skippedFiles > 0 || skippedLabels > 0))
            Console.WriteLine($"[--ignore-missing] hedef surumde bulunmayan/uyumsuz {skippedFiles} dosya ve {skippedLabels} etiket atlandi");
        Console.WriteLine($"Msg SARC {inner.Raw.Length:N0} -> {innerNew.Length:N0} B; paket {packBytes.Length:N0} -> {packNew.Length:N0} B -> {packOut}");

        byte[]? fontBytes = null;
        long fontDelta = 0;
        HashSet<int>? fontCps = null;
        if (fontNew != null && fontOrig != null)
        {
            fontBytes = File.ReadAllBytes(fontNew);
            var fArc = Sarc.Parse(fontBytes);
            if (fArc.Files.Any(f => f.Name == "Normal_00.bffnt"))
                fontCps = Bffnt.CodePoints(Yaz0.Decompress(fArc.Get("Normal_00.bffnt")), out _);
            fontDelta = Yaz0.Decompress(fontBytes).Length - (long)Yaz0.Decompress(File.ReadAllBytes(fontOrig)).Length;
            var fontOut = Path.Combine(outRoot, "Font", Path.GetFileName(fontOrig));
            Directory.CreateDirectory(Path.GetDirectoryName(fontOut)!);
            File.WriteAllBytes(fontOut, fontBytes);
            Console.WriteLine($"Yazi tipi -> {fontOut} (acik boyut farki {fontDelta:+#;-#;0} B)");
        }

        if (fontCps != null)
        {
            var missingChars = new Dictionary<char, int>();
            foreach (var trFile in Directory.Exists(trDir) ? Directory.GetFiles(trDir, "*.json", SearchOption.AllDirectories) : Array.Empty<string>())
            {
                if (Path.GetFileName(trFile).StartsWith('_')) continue;
                var j = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(trFile, Encoding.UTF8), Json)!;
                foreach (var e in j.Entries)
                {
                    if (string.IsNullOrEmpty(e.Tr)) continue;
                    foreach (var c in TagRx.Replace(e.Tr, ""))
                        if (c >= 0x20 && !fontCps.Contains(c))
                            missingChars[c] = missingChars.TryGetValue(c, out var cnt) ? cnt + 1 : 1;
                }
            }
            if (missingChars.Count > 0)
                Console.WriteLine("UYARI: Yazi tipinde olmayan karakterler: " + string.Join("  ", missingChars.OrderByDescending(k => k.Value).Select(k => $"{k.Key}(U+{(int)k.Key:X4})x{k.Value}")));
            else
                Console.WriteLine("Yazi tipi kontrolu: cevrilen tum karakterler Normal_00.bffnt icinde mevcut.");
        }

        if (rstbPath != null)
        {
            var rstb = Rstb.Load(rstbPath);
            string msgRes = msgName.Replace(".ssarc", ".sarc");
            var grow = new List<(string name, long delta)>
            {
                (msgRes, innerNew.Length - (long)inner.Raw.Length),
                (packRel, packNew.Length - (long)packBytes.Length),
            };
            if (fontBytes != null) grow.Add(("Font/" + Path.GetFileNameWithoutExtension(fontOrig!) + ".bfarc", fontDelta));
            foreach (var (name, delta) in grow)
            {
                var v = rstb.Get(name);
                if (v == null) { Console.WriteLine($"RSTB: {name} kaydi yok (oyun boyutu dosyadan alir)"); continue; }
                if (delta <= 0) { Console.WriteLine($"RSTB: {name} = {v} (buyumedi, ayni kaldi)"); continue; }
                uint nv = (uint)(v.Value + B.AlignUp(delta, 32) + 0x1000);
                rstb.Set(name, nv);
                Console.WriteLine($"RSTB: {name} {v} -> {nv}");
            }
            var rstbOut = Path.Combine(outRoot, "System/Resource/ResourceSizeTable.product.srsizetable");
            Directory.CreateDirectory(Path.GetDirectoryName(rstbOut)!);
            var saved = rstb.Save();
            if (!B.Same(Yaz0.Decompress(saved), rstb.Data)) throw new Exception("RSTB dogrulamasi basarisiz");
            File.WriteAllBytes(rstbOut, saved);
            Console.WriteLine($"RSTB -> {rstbOut}");
        }
        Console.WriteLine("TAMAM");
        return 0;
    }

    // ---------------------------------------------------------------- fontinfo: TGLP basligi ve karakter listesi
    static int FontInfo(string path)
    {
        var arc = Sarc.Parse(File.ReadAllBytes(path));
        foreach (var f in arc.Files)
        {
            var d = Yaz0.Decompress(arc.Get(f.Name));
            if (B.Magic(d, 0, 4) != "FFNT") continue;
            Console.WriteLine($"== {f.Name}  surum 0x{B.U32(d, 8):X8}  {d.Length:N0} B");
            for (int o = 0; o + 8 < d.Length; o += 4)
            {
                string mg = B.Magic(d, o, 4);
                if (mg == "FINF")
                    Console.WriteLine($"  FINF @0x{o:X}: tip {d[o + 8]} yukseklik {d[o + 9]} genislik {d[o + 10]} ascent {d[o + 11]} satir {B.U16(d, o + 12)} yedek-karakter 0x{B.U16(d, o + 14):X}");
                if (mg == "TGLP")
                {
                    Console.WriteLine($"  TGLP @0x{o:X}: hucre {d[o + 8]}x{d[o + 9]} sayfa {d[o + 10]} maxgen {d[o + 11]} sayfaboyu {B.U32(d, o + 12):N0} taban {B.U16(d, o + 16)} bicim 0x{B.U16(d, o + 18):X} " +
                        $"satir/sutun {B.U16(d, o + 20)}x{B.U16(d, o + 22)} sayfa {B.U16(d, o + 24)}x{B.U16(d, o + 26)} veri@0x{B.U32(d, o + 28):X}");
                    break;
                }
            }
            var cps = Bffnt.CodePoints(d, out _).OrderBy(c => c).ToList();
            if (cps.Count < 400) Console.WriteLine("  karakterler: " + string.Concat(cps.Select(c => c < 0x10000 ? ((char)c).ToString() : "?")));
        }
        return 0;
    }

    // ---------------------------------------------------------------- charset: metinlerde kullanilan karakterler / fontta eksik olanlar
    static int Charset(string textDir, string fontPath, string fontFile)
    {
        var arc = Sarc.Parse(File.ReadAllBytes(fontPath));
        var cps = Bffnt.CodePoints(Yaz0.Decompress(arc.Get(fontFile)), out _);
        var used = new Dictionary<char, int>();
        foreach (var file in Directory.GetFiles(textDir, "*.json", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file).StartsWith('_')) continue;
            var j = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(file, Encoding.UTF8), Json)!;
            if (j.File.StartsWith("ActorType/MapConst") ) continue; // (gelistirici notlari, Japonca)
            foreach (var e in j.Entries)
                foreach (var c in TagRx.Replace(e.Tr ?? e.En, ""))
                    if (c >= 0x20) used[c] = used.TryGetValue(c, out var n) ? n + 1 : 1;
        }
        var miss = used.Where(kv => !cps.Contains(kv.Key)).OrderByDescending(kv => kv.Value).ToList();
        Console.WriteLine($"{used.Count} farkli karakter kullaniliyor; {fontFile} icinde eksik: {miss.Count}");
        Console.WriteLine("  " + string.Join("  ", miss.Take(80).Select(kv => $"{kv.Key}(U+{(int)kv.Key:X4})x{kv.Value}")));
        return 0;
    }

    // ---------------------------------------------------------------- mergefont: 1.9.0 External/Ancient + TR Normal/Caption/Special
    static int MergeFont(string origPath, string trPath, string outPath)
    {
        var origRaw = File.ReadAllBytes(origPath);
        var origArc = Sarc.Parse(origRaw);
        var trArc = Sarc.Parse(File.ReadAllBytes(trPath));
        string[] takeFromTr = { "Special_00.bffnt", "Caption_00.bffnt", "Normal_00.bffnt", "NormalS_00.bffnt" };
        var repl = new Dictionary<string, byte[]>();
        foreach (var name in takeFromTr)
        {
            if (origArc.Files.Any(f => f.Name == name) && trArc.Files.Any(f => f.Name == name))
                repl[name] = trArc.Get(name);
        }
        var mergedSarc = origArc.Build(repl);
        var mergedYaz0 = Yaz0.Compress(mergedSarc, origRaw);
        if (!B.Same(Yaz0.Decompress(mergedYaz0), mergedSarc)) throw new Exception("MergeFont Yaz0 dogrulamasi basarisiz");
        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
        File.WriteAllBytes(outPath, mergedYaz0);
        Console.WriteLine($"Hibrit 1.9.0 font -> {outPath} ({mergedYaz0.Length:N0} B, acik {mergedSarc.Length:N0} B; korunan: Ancient_00 + External_00)");
        return FontCheck(outPath, "çÇğĞıİöÖşŞüÜ");
    }

    // ---------------------------------------------------------------- fontcheck
    static int FontCheck(string path, string chars)
    {
        var arc = Sarc.Parse(File.ReadAllBytes(path));
        Console.WriteLine($"{path}: {arc.Files.Count} dosya");
        foreach (var f in arc.Files)
        {
            var d = Yaz0.Decompress(arc.Get(f.Name));
            if (B.Magic(d, 0, 4) != "FFNT") { Console.WriteLine($"  {f.Name} ({d.Length:N0} B)"); continue; }
            var cps = Bffnt.CodePoints(d, out var info);
            var missing = chars.Where(c => !cps.Contains(c)).ToArray();
            Console.WriteLine($"  {f.Name}: {cps.Count} karakter, {info}, 'A' {(cps.Contains('A') ? "var" : "YOK")}, eksik: {(missing.Length == 0 ? "-" : new string(missing))}");
        }
        return 0;
    }

    // ---------------------------------------------------------------- ortak yardimci: cevrilmeyecek satirlar
    static bool IsSkippable(string file, string en)
    {
        if (string.IsNullOrWhiteSpace(en)) return true;
        if (file.StartsWith("ActorType/MapConst", StringComparison.Ordinal) ||
            file.StartsWith("StaticMsg/StaffRoll", StringComparison.Ordinal) ||
            file.StartsWith("StaticMsg/GrammarArticle", StringComparison.Ordinal) ||
            file.StartsWith("StaticMsg/CharExtraction", StringComparison.Ordinal))
            return true;
        foreach (var c in en)
            if ((c >= '\u3040' && c <= '\u30FF') || (c >= '\u4E00' && c <= '\u9FFF'))
                return true;
        return false;
    }

    static string TrLower(string s) => s
        .Replace('İ', 'i')
        .Replace('I', 'ı')
        .Replace('Ğ', 'ğ')
        .Replace('Ü', 'ü')
        .Replace('Ş', 'ş')
        .Replace('Ö', 'ö')
        .Replace('Ç', 'ç')
        .ToLowerInvariant();

    static string PhaseOf(string cat) => cat switch
    {
        "LayoutMsg" or "StaticMsg" or "Tips" or "QuestMsg" or "DemoMsg" or "ShoutMsg" => "Faz 1",
        "ActorType" => "Faz 2",
        "EventFlowMsg" => "Faz 3",
        _ => "Diger",
    };

    // ---------------------------------------------------------------- status
    static int Status(string enDir, string trDir)
    {
        var trMap = new Dictionary<string, HashSet<string>>();
        if (Directory.Exists(trDir))
        {
            foreach (var f in Directory.GetFiles(trDir, "*.json", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(f).StartsWith('_')) continue;
                var j = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(f, Encoding.UTF8), Json)!;
                if (!trMap.TryGetValue(j.File, out var set)) trMap[j.File] = set = new HashSet<string>();
                foreach (var e in j.Entries)
                    if (!string.IsNullOrEmpty(e.Tr)) set.Add(e.Label);
            }
        }

        var catStats = new Dictionary<string, (int files, int total, int done)>();
        int totalFiles = 0;
        foreach (var f in Directory.GetFiles(enDir, "*.json", SearchOption.AllDirectories).OrderBy(x => x))
        {
            if (Path.GetFileName(f).StartsWith('_')) continue;
            var j = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(f, Encoding.UTF8), Json)!;
            totalFiles++;
            string cat = j.File.Contains('/') ? j.File[..j.File.IndexOf('/')] : "Kok";
            trMap.TryGetValue(j.File, out var doneSet);
            int t = 0, d = 0;
            foreach (var e in j.Entries)
            {
                if (IsSkippable(j.File, e.En)) continue;
                t++;
                if (doneSet != null && doneSet.Contains(e.Label)) d++;
            }
            catStats.TryGetValue(cat, out var prev);
            catStats[cat] = (prev.files + 1, prev.total + t, prev.done + d);
        }

        Console.WriteLine($"Toplam dosya: {totalFiles}");
        Console.WriteLine($"{"Kategori",-15} {"Faz",-6} {"Dosya",6} {"Cevrilebilir",13} {"Cevrilen",10} {"Oran",8}");
        Console.WriteLine(new string('-', 62));

        var phaseStats = new Dictionary<string, (int files, int total, int done)>();
        foreach (var kv in catStats.OrderBy(k => PhaseOf(k.Key)).ThenBy(k => k.Key))
        {
            string ph = PhaseOf(kv.Key);
            var (files, total, done) = kv.Value;
            double pct = total > 0 ? done * 100.0 / total : 100.0;
            Console.WriteLine($"{kv.Key,-15} {ph,-6} {files,6} {total,13:N0} {done,10:N0} {pct,7:F1}%");
            phaseStats.TryGetValue(ph, out var p);
            phaseStats[ph] = (p.files + files, p.total + total, p.done + done);
        }

        Console.WriteLine(new string('-', 62));
        int grandTotal = 0, grandDone = 0;
        foreach (var ph in new[] { "Faz 1", "Faz 2", "Faz 3" })
        {
            phaseStats.TryGetValue(ph, out var s);
            double pct = s.total > 0 ? s.done * 100.0 / s.total : 0.0;
            Console.WriteLine($"{ph + " TOPLAM",-22} {s.files,6} {s.total,13:N0} {s.done,10:N0} {pct,7:F1}%");
            grandTotal += s.total;
            grandDone += s.done;
        }
        double gpct = grandTotal > 0 ? grandDone * 100.0 / grandTotal : 0.0;
        Console.WriteLine($"{"GENEL TOPLAM",-22} {totalFiles,6} {grandTotal,13:N0} {grandDone,10:N0} {gpct,7:F1}%");
        return 0;
    }

    // ---------------------------------------------------------------- qa
    static int Qa(string[] a)
    {
        if (a.Length < 3) return Usage();
        string enDir = a[1], trDir = a[2];
        string? glossaryPath = null, fontPath = null;
        for (int i = 3; i < a.Length; i++)
        {
            if (a[i] == "--glossary" && i + 1 < a.Length) glossaryPath = a[++i];
            else if (a[i] == "--font" && i + 1 < a.Length) fontPath = a[++i];
        }

        var enMap = new Dictionary<string, Dictionary<string, string>>();
        foreach (var f in Directory.GetFiles(enDir, "*.json", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(f).StartsWith('_')) continue;
            var j = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(f, Encoding.UTF8), Json)!;
            var dict = new Dictionary<string, string>();
            foreach (var e in j.Entries) dict[e.Label] = e.En;
            enMap[j.File] = dict;
        }

        GlossaryJ? glossary = null;
        if (glossaryPath != null)
            glossary = JsonSerializer.Deserialize<GlossaryJ>(File.ReadAllText(glossaryPath, Encoding.UTF8), Json);

        HashSet<int>? fontCps = null, specialCps = null, externalCps = null;
        if (fontPath != null)
        {
            var fArc = Sarc.Parse(File.ReadAllBytes(fontPath));
            fontCps = Bffnt.CodePoints(Yaz0.Decompress(fArc.Get("Normal_00.bffnt")), out _);
            if (fArc.Files.Any(f => f.Name == "Special_00.bffnt"))
                specialCps = Bffnt.CodePoints(Yaz0.Decompress(fArc.Get("Special_00.bffnt")), out _);
            if (fArc.Files.Any(f => f.Name == "External_00.bffnt"))
                externalCps = Bffnt.CodePoints(Yaz0.Decompress(fArc.Get("External_00.bffnt")), out _);
        }

        int scannedFiles = 0, scannedLines = 0, errors = 0, warnings = 0;
        foreach (var f in Directory.GetFiles(trDir, "*.json", SearchOption.AllDirectories).OrderBy(x => x))
        {
            if (Path.GetFileName(f).StartsWith('_')) continue;
            scannedFiles++;
            var j = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(f, Encoding.UTF8), Json)!;
            if (!enMap.TryGetValue(j.File, out var origEntries))
            {
                Console.WriteLine($"HATA [{j.File}]: en klasorunde karsiligi yok");
                errors++;
                continue;
            }
            bool isCookEffect = j.File == "StaticMsg/CookEffect.msbt";
            bool isDialogue = j.File.StartsWith("EventFlowMsg/", StringComparison.Ordinal) || j.File.StartsWith("DemoMsg/", StringComparison.Ordinal);

            foreach (var e in j.Entries)
            {
                if (string.IsNullOrEmpty(e.Tr)) continue;
                scannedLines++;
                if (!origEntries.TryGetValue(e.Label, out var src))
                {
                    Console.WriteLine($"HATA [{j.File} :: {e.Label}]: en icinde etiket yok");
                    errors++;
                    continue;
                }

                var ts = Tags(src);
                var tt = Tags(e.Tr);
                if (!ts.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(tt.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal))
                {
                    Console.WriteLine($"HATA [{j.File} :: {e.Label}]: kontrol etiketleri orijinalle ayni degil");
                    errors++;
                }
                var trClean = TagRx.Replace(e.Tr, "");
                var srcClean = TagRx.Replace(src, "");
                if (trClean.Contains("{{") || trClean.Contains("}}"))
                {
                    Console.WriteLine($"HATA [{j.File} :: {e.Label}]: bozuk {{{{ }}}} etiketi");
                    errors++;
                }

                if (fontCps != null)
                {
                    var badChars = trClean.Where(c => c >= 0x20 && !fontCps.Contains(c) && !(externalCps != null && externalCps.Contains(c)) && !(c == '©' && srcClean.Contains('©'))).Distinct().ToArray();
                    if (badChars.Length > 0)
                    {
                        Console.WriteLine($"HATA [{j.File} :: {e.Label}]: Normal_00/External_00 icinde olmayan karakter(ler): {new string(badChars)}");
                        errors++;
                    }
                    bool isSpecialTitle = j.File == "StaticMsg/LocationMarker.msbt" ||
                        ((j.File == "ActorType/SiteBoss.msbt" || j.File == "ActorType/LastBoss.msbt" ||
                          j.File == "ActorType/Dragon.msbt" || j.File == "ActorType/GiantEnemy.msbt") &&
                         e.Label.EndsWith("_Name", StringComparison.Ordinal));
                    if (specialCps != null && isSpecialTitle)
                    {
                        var badSpecial = trClean.Where(c => c >= 0x20 && !specialCps.Contains(c)).Distinct().ToArray();
                        if (badSpecial.Length > 0)
                        {
                            Console.WriteLine($"HATA [{j.File} :: {e.Label}]: Special_00.bffnt icinde olmayan karakter(ler): {new string(badSpecial)}");
                            errors++;
                        }
                    }
                }

                if (isCookEffect && e.Label.Contains("_Name", StringComparison.Ordinal) && src.EndsWith(" ") && !e.Tr.EndsWith(" "))
                {
                    Console.WriteLine($"HATA [{j.File} :: {e.Label}]: CookEffect on ekindeki sondaki bosluk silinmis");
                    errors++;
                }

                if (glossary != null)
                {
                    var trLower = TrLower(trClean);
                    var rawLower = TrLower(e.Tr);
                    foreach (var ban in glossary.BannedPatterns)
                    {
                        if (!string.IsNullOrEmpty(ban.Pattern) && rawLower.Contains(TrLower(ban.Pattern), StringComparison.Ordinal))
                        {
                            Console.WriteLine($"HATA [{j.File} :: {e.Label}]: yasak kalip '{ban.Pattern}' ({ban.Reason})");
                            errors++;
                        }
                    }
                    var trLowerNorm = Regex.Replace(trLower, @"\s+", " ");
                    var srcCleanNorm = Regex.Replace(srcClean, @"\s+", " ");
                    foreach (var rule in glossary.Enforce)
                    {
                        if (Regex.IsMatch(srcCleanNorm, $@"\b{Regex.Escape(rule.En)}\b", RegexOptions.IgnoreCase) &&
                            !trLowerNorm.Contains(TrLower(rule.TrStem), StringComparison.Ordinal))
                        {
                            Console.WriteLine($"UYARI [{j.File} :: {e.Label}]: '{rule.En}' icin sozlukte '{rule.TrStem}*' bekleniyor -> {Short(trClean)}");
                            warnings++;
                        }
                    }
                }

                if (isDialogue)
                {
                    var pageSplit = TagRx.Replace(e.Tr.Replace("{{0:4}}", "\n", StringComparison.Ordinal), "");
                    foreach (var line in pageSplit.Split('\n'))
                    {
                        if (line.Length > 58)
                        {
                            Console.WriteLine($"UYARI [{j.File} :: {e.Label}]: satir {line.Length} karakter (>58) -> {Short(line)}");
                            warnings++;
                            break;
                        }
                    }
                }
            }
        }

        Console.WriteLine($"QA ozeti: {scannedFiles} dosya, {scannedLines} cevrilen satir, {errors} hata, {warnings} uyari");
        Console.WriteLine(errors == 0 ? "QA GECTI" : "QA BASARISIZ");
        return errors == 0 ? 0 : 1;
    }

    // ---------------------------------------------------------------- packdump: grup manifestindeki dosyalari parcali kompakt metin olarak cikar
    static int PackDump(string enEventDir, string manifestPath, string outDir, int maxLinesPerPart, string? skipDoneTrDir = null)
    {
        Directory.CreateDirectory(outDir);
        foreach (var old in Directory.GetFiles(outDir, "part*.txt")) File.Delete(old);
        var manifestFiles = File.ReadAllLines(manifestPath, Encoding.UTF8)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Split('\t')[0].Trim())
            .ToList();

        int partIdx = 1, curCount = 0, totalEntries = 0;
        var sb = new StringBuilder();
        void Flush()
        {
            if (sb.Length == 0) return;
            File.WriteAllText(Path.Combine(outDir, $"part{partIdx:D2}.txt"), sb.ToString(), new UTF8Encoding(false));
            partIdx++;
            curCount = 0;
            sb.Clear();
        }

        foreach (var fn in manifestFiles)
        {
            var j = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(Path.Combine(enEventDir, fn), Encoding.UTF8), Json)!;
            var trans = j.Entries.Where(e => !IsSkippable(j.File, e.En)).ToList();
            if (skipDoneTrDir != null && File.Exists(Path.Combine(skipDoneTrDir, fn)))
            {
                var done = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(Path.Combine(skipDoneTrDir, fn), Encoding.UTF8), Json)!
                    .Entries.Where(e => !string.IsNullOrEmpty(e.Tr)).Select(e => e.Label).ToHashSet();
                trans = trans.Where(e => !done.Contains(e.Label)).ToList();
            }
            if (trans.Count == 0) continue;
            if (curCount > 0 && curCount + trans.Count > maxLinesPerPart) Flush();
            sb.AppendLine($"=== FILE: {j.File} ({trans.Count} entries) ===");
            foreach (var e in trans)
            {
                string escaped = e.En.Replace("\\", "\\\\").Replace("\n", "\\n");
                sb.AppendLine($"[{e.Label}] {escaped}");
                curCount++;
                totalEntries++;
            }
            sb.AppendLine();
        }
        Flush();
        Console.WriteLine($"PackDump: {manifestFiles.Count} dosya, {totalEntries} cevrilebilir satir -> {partIdx - 1} parca ({outDir})");
        return 0;
    }

    // ---------------------------------------------------------------- packapply: kompakt JSON cevirileri uygula + eksik ve QA kontrolu yap
    static int PackApply(string[] a)
    {
        string enEventDir = a[1], trEventDir = a[2], manifestPath = a[3], chunksDir = a[4];
        string? glossaryPath = null, fontPath = null;
        for (int i = 5; i < a.Length; i++)
        {
            if (a[i] == "--glossary" && i + 1 < a.Length) glossaryPath = a[++i];
            else if (a[i] == "--font" && i + 1 < a.Length) fontPath = a[++i];
        }

        Directory.CreateDirectory(trEventDir);
        var merged = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        if (Directory.Exists(chunksDir))
        {
            foreach (var cf in Directory.GetFiles(chunksDir, "*.json").OrderBy(x => x))
            {
                var chunk = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(cf, Encoding.UTF8), Json)!;
                foreach (var (fileKey, entries) in chunk)
                {
                    string normKey = fileKey.StartsWith("EventFlowMsg/", StringComparison.Ordinal) ? fileKey : "EventFlowMsg/" + fileKey;
                    if (!merged.TryGetValue(normKey, out var d)) merged[normKey] = d = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (var (lbl, trVal) in entries) d[lbl] = trVal;
                }
            }
        }

        GlossaryJ? glossary = glossaryPath != null ? JsonSerializer.Deserialize<GlossaryJ>(File.ReadAllText(glossaryPath, Encoding.UTF8), Json) : null;
        HashSet<int>? fontCps = null, externalCps = null;
        if (fontPath != null)
        {
            var fArc = Sarc.Parse(File.ReadAllBytes(fontPath));
            fontCps = Bffnt.CodePoints(Yaz0.Decompress(fArc.Get("Normal_00.bffnt")), out _);
            if (fArc.Files.Any(f => f.Name == "External_00.bffnt"))
                externalCps = Bffnt.CodePoints(Yaz0.Decompress(fArc.Get("External_00.bffnt")), out _);
        }

        var manifestFiles = File.ReadAllLines(manifestPath, Encoding.UTF8)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Split('\t')[0].Trim())
            .ToList();

        int totalReq = 0, totalDone = 0, errors = 0, warnings = 0;
        var missingSample = new List<string>();

        foreach (var fn in manifestFiles)
        {
            var enPath = Path.Combine(enEventDir, fn);
            var trPath = Path.Combine(trEventDir, fn);
            var j = File.Exists(trPath)
                ? JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(trPath, Encoding.UTF8), Json)!
                : JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(enPath, Encoding.UTF8), Json)!;
            var enOrig = JsonSerializer.Deserialize<MsgFileJ>(File.ReadAllText(enPath, Encoding.UTF8), Json)!;
            var origMap = enOrig.Entries.ToDictionary(x => x.Label, x => x.En);

            merged.TryGetValue(j.File, out var patchEntries);
            bool anyTr = false;
            foreach (var e in j.Entries)
            {
                e.En = origMap[e.Label]; // en her zaman orijinal kalsin
                if (IsSkippable(j.File, e.En)) { e.Tr = null; continue; }
                totalReq++;
                if (patchEntries != null && patchEntries.TryGetValue(e.Label, out var newTr) && !string.IsNullOrEmpty(newTr))
                {
                    e.Tr = newTr
                        .Replace("\u2026", "...")
                        .Replace('\u2018', '\'')
                        .Replace('\u2019', '\'')
                        .Replace('\u201C', '"')
                        .Replace('\u201D', '"')
                        .Replace('\u25C6', '\u2666')
                        .Replace('\u00FB', 'u')
                        .Replace('\u00DB', 'U');
                }
                if (!string.IsNullOrEmpty(e.Tr))
                {
                    anyTr = true;
                    totalDone++;
                    var src = e.En;
                    var ts = Tags(src);
                    var tt = Tags(e.Tr);
                    if (!ts.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(tt.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal))
                    {
                        Console.WriteLine($"HATA [{j.File} :: {e.Label}]: kontrol etiketleri farkli | EN: {string.Join(" ", ts)} | TR: {string.Join(" ", tt)}");
                        errors++;
                    }
                    var trClean = TagRx.Replace(e.Tr, "");
                    var srcClean = TagRx.Replace(src, "");
                    if (trClean.Contains("{{") || trClean.Contains("}}"))
                    {
                        Console.WriteLine($"HATA [{j.File} :: {e.Label}]: bozuk {{{{ }}}} etiketi");
                        errors++;
                    }
                    // Bos renk etiketi kontrolu (orijinalde dolu kelime sarmalanmissa TR'de bos kalmasin)
                    int enEmptyColor = Regex.Matches(src, @"\{\{0:3:[0-9A-Fa-f]{4}\}\}(?:\{\{[^{}]*\}\}|\s)*\{\{0:3:FFFF\}\}").Count;
                    int trEmptyColor = Regex.Matches(e.Tr, @"\{\{0:3:[0-9A-Fa-f]{4}\}\}(?:\{\{[^{}]*\}\}|\s)*\{\{0:3:FFFF\}\}").Count;
                    if (trEmptyColor > enEmptyColor)
                    {
                        Console.WriteLine($"UYARI [{j.File} :: {e.Label}]: bos renk etiketi tespit edildi (kelime renk disinda kalmis)");
                        warnings++;
                    }
                    if (fontCps != null)
                    {
                        var badChars = trClean.Where(c => c >= 0x20 && !fontCps.Contains(c) && !(externalCps != null && externalCps.Contains(c)) && !(c == '©' && srcClean.Contains('©'))).Distinct().ToArray();
                        if (badChars.Length > 0)
                        {
                            Console.WriteLine($"HATA [{j.File} :: {e.Label}]: fontta olmayan karakter(ler): {new string(badChars)}");
                            errors++;
                        }
                    }
                    if (glossary != null)
                    {
                        var trLower = TrLower(trClean);
                        var rawLower = TrLower(e.Tr);
                        foreach (var ban in glossary.BannedPatterns)
                        {
                            if (!string.IsNullOrEmpty(ban.Pattern) && rawLower.Contains(TrLower(ban.Pattern), StringComparison.Ordinal))
                            {
                                Console.WriteLine($"HATA [{j.File} :: {e.Label}]: yasak kalip '{ban.Pattern}' ({ban.Reason})");
                                errors++;
                            }
                        }
                        var trLowerNorm = Regex.Replace(trLower, @"\s+", " ");
                        var srcCleanNorm = Regex.Replace(srcClean, @"\s+", " ");
                        foreach (var rule in glossary.Enforce)
                        {
                            if (Regex.IsMatch(srcCleanNorm, $@"\b{Regex.Escape(rule.En)}\b", RegexOptions.IgnoreCase) &&
                                !trLowerNorm.Contains(TrLower(rule.TrStem), StringComparison.Ordinal))
                            {
                                Console.WriteLine($"UYARI [{j.File} :: {e.Label}]: '{rule.En}' icin '{rule.TrStem}*' bekleniyor -> {Short(trClean)}");
                                warnings++;
                            }
                        }
                    }
                    var pageSplit = TagRx.Replace(e.Tr.Replace("{{0:4}}", "\n", StringComparison.Ordinal), "");
                    foreach (var line in pageSplit.Split('\n'))
                    {
                        if (line.Length > 58)
                        {
                            Console.WriteLine($"UYARI [{j.File} :: {e.Label}]: satir {line.Length} karakter (>58) -> {Short(line)}");
                            warnings++;
                            break;
                        }
                    }
                }
                else if (missingSample.Count < 25)
                {
                    missingSample.Add($"{j.File} :: {e.Label}");
                }
            }
            if (anyTr)
                File.WriteAllText(trPath, JsonSerializer.Serialize(j, Json), new UTF8Encoding(false));
        }

        int missing = totalReq - totalDone;
        Console.WriteLine($"PackApply ozeti: {totalDone}/{totalReq} satir cevrildi (eksik: {missing}), {errors} hata, {warnings} uyari");
        if (missing > 0)
            Console.WriteLine("Eksik ornekler: " + string.Join(", ", missingSample));
        return (errors == 0 && missing == 0) ? 0 : 1;
    }
}
