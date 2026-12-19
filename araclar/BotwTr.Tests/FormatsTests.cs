using System.Text;
using BotwTr;
using Xunit;

namespace BotwTr.Tests;

public sealed class FormatsTests
{
    [Fact]
    public void Crc32_StandardVector_MatchesExpected()
    {
        uint crc = Crc32.Of(Encoding.ASCII.GetBytes("123456789"));
        Assert.Equal(0xCBF43926u, crc);
    }

    [Fact]
    public void Yaz0_CompressDecompress_IsBitExact_AndPreservesHeaderAlignment()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 64; i++)
            sb.Append($"Hyrule Kralligi - Felaket Ganon - Satir {i:D2} - çÇğĞıİöÖşŞüÜ\n");
        byte[] original = Encoding.UTF8.GetBytes(sb.ToString());

        // Synthetic 16-byte template header with 0x1000 Switch alignment
        byte[] template = new byte[16];
        Encoding.ASCII.GetBytes("Yaz0").CopyTo(template, 0);
        template[10] = 0x10; // big-endian 0x00001000 at offset 8

        byte[] compressed = Yaz0.Compress(original, template);
        Assert.Equal("Yaz0", Encoding.ASCII.GetString(compressed, 0, 4));
        Assert.Equal(0x1000u, (uint)((compressed[8] << 24) | (compressed[9] << 16) | (compressed[10] << 8) | compressed[11]));
        Assert.True(compressed.Length < original.Length);

        byte[] restored = Yaz0.Decompress(compressed);
        Assert.True(B.Same(original, restored));
    }

    [Fact]
    public void Yaz0_RandomIncompressibleData_RoundtripsBitExact()
    {
        var rng = new Random(1396);
        byte[] data = new byte[2048];
        rng.NextBytes(data);

        byte[] compressed = Yaz0.Compress(data);
        byte[] restored = Yaz0.Decompress(compressed);
        Assert.True(B.Same(data, restored));
    }

    [Fact]
    public void Sarc_SyntheticArchive_ParseBuildAndReplace_IsLossless()
    {
        byte[] sarcRaw = CreateMinimalSarc("hello.txt", Encoding.UTF8.GetBytes("Hello Hyrule!"));
        var parsed = Sarc.Parse(sarcRaw);
        Assert.Single(parsed.Files);
        Assert.Equal("hello.txt", parsed.Files[0].Name);
        Assert.Equal("Hello Hyrule!", Encoding.UTF8.GetString(parsed.Get("hello.txt")));

        byte[] newPayload = Encoding.UTF8.GetBytes("Merhaba Hyrule — çÇğĞıİöÖşŞüÜ!");
        byte[] rebuilt = parsed.Build(new Dictionary<string, byte[]> { ["hello.txt"] = newPayload });
        var reparsed = Sarc.Parse(rebuilt);
        Assert.Equal("Merhaba Hyrule — çÇğĞıİöÖşŞüÜ!", Encoding.UTF8.GetString(reparsed.Get("hello.txt")));
    }

    [Fact]
    public void Msbt_TurkishCharsAndControlTags_RoundtripLossless()
    {
        byte[] msbtRaw = CreateMinimalMsbt(new[] { ("0000", "Hello"), ("0001", "World") });
        var msbt = Msbt.Parse(msbtRaw);
        Assert.Equal(2, msbt.Labels.Count);
        Assert.Equal("Hello", msbt.Texts[0]);
        Assert.Equal("World", msbt.Texts[1]);

        string tr0 = "{{0:3:0000}}Felaket Ganon'u{{0:3:FFFF}} yenmek için{{0:4}}Şampiyon Tuniği kuşan: çÇğĞıİöÖşŞüÜ.";
        string tr1 = "Büyük Plato — Malanya'nın Pınarı";

        byte[] built = msbt.Build(new List<string> { tr0, tr1 });
        var reparsed = Msbt.Parse(built);

        Assert.Equal(tr0, reparsed.Texts[0]);
        Assert.Equal(tr1, reparsed.Texts[1]);
        // Second roundtrip must be byte-for-byte identical
        Assert.True(B.Same(built, reparsed.Build(reparsed.Texts)));
    }

    [Fact]
    public void Rstb_LoadGetSetSave_WorksCorrectly()
    {
        string key = "Message/Msg_EUen.product.sarc";
        uint crc = Crc32.Of(Encoding.ASCII.GetBytes(key));

        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
            bw.Write(Encoding.ASCII.GetBytes("RSTB"));
            bw.Write(1u); // ncrc
            bw.Write(0u); // nname
            bw.Write(crc);
            bw.Write(6481120u);
        }

        string tmp = Path.Combine(Path.GetTempPath(), $"botwtr_test_{Guid.NewGuid():N}.srsizetable");
        try
        {
            File.WriteAllBytes(tmp, Yaz0.Compress(ms.ToArray()));
            var rstb = Rstb.Load(tmp);
            Assert.Equal(6481120u, rstb.Get(key));
            Assert.Null(rstb.Get("Nonexistent/File.pack"));

            rstb.Set(key, 6500000u);
            File.WriteAllBytes(tmp, rstb.Save());

            var reloaded = Rstb.Load(tmp);
            Assert.Equal(6500000u, reloaded.Get(key));
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    // ---- Helpers for synthetic zero-copyright Nintendo container fixtures ----
    private static byte[] CreateMinimalSarc(string fileName, byte[] payload)
    {
        uint hash = 0;
        foreach (byte b in Encoding.ASCII.GetBytes(fileName))
            hash = hash * 0x65u + b;

        byte[] nameBytes = Encoding.ASCII.GetBytes(fileName + "\0");
        int namePadded = (nameBytes.Length + 3) & ~3;

        int sfatOff = 0x14;
        int sfntOff = sfatOff + 12 + 16; // 1 entry
        int dataOff = (sfntOff + 8 + namePadded + 7) & ~7;
        int totalSize = dataOff + payload.Length;

        byte[] buf = new byte[totalSize];
        Encoding.ASCII.GetBytes("SARC").CopyTo(buf, 0);
        BitConverter.GetBytes((ushort)0x14).CopyTo(buf, 4);
        BitConverter.GetBytes((ushort)0xFEFF).CopyTo(buf, 6);
        BitConverter.GetBytes((uint)totalSize).CopyTo(buf, 8);
        BitConverter.GetBytes((uint)dataOff).CopyTo(buf, 12);
        BitConverter.GetBytes((ushort)0x0100).CopyTo(buf, 16);

        Encoding.ASCII.GetBytes("SFAT").CopyTo(buf, sfatOff);
        BitConverter.GetBytes((ushort)0x0C).CopyTo(buf, sfatOff + 4);
        BitConverter.GetBytes((ushort)1).CopyTo(buf, sfatOff + 6);
        BitConverter.GetBytes(0x65u).CopyTo(buf, sfatOff + 8);
        BitConverter.GetBytes(hash).CopyTo(buf, sfatOff + 12);
        BitConverter.GetBytes(0x01000000u).CopyTo(buf, sfatOff + 16); // has name at word offset 0
        BitConverter.GetBytes(0u).CopyTo(buf, sfatOff + 20);
        BitConverter.GetBytes((uint)payload.Length).CopyTo(buf, sfatOff + 24);

        Encoding.ASCII.GetBytes("SFNT").CopyTo(buf, sfntOff);
        BitConverter.GetBytes((ushort)0x08).CopyTo(buf, sfntOff + 4);
        nameBytes.CopyTo(buf, sfntOff + 8);

        payload.CopyTo(buf, dataOff);
        return buf;
    }

    private static byte[] CreateMinimalMsbt((string Label, string Text)[] items)
    {
        // Build LBL1 (1 hash slot containing all labels)
        using var lbl = new MemoryStream();
        using (var bw = new BinaryWriter(lbl, Encoding.ASCII, leaveOpen: true))
        {
            bw.Write(1u); // slot count
            bw.Write((uint)items.Length);
            bw.Write(12u); // offset to label records
            for (int i = 0; i < items.Length; i++)
            {
                byte[] lb = Encoding.ASCII.GetBytes(items[i].Label);
                bw.Write((byte)lb.Length);
                bw.Write(lb);
                bw.Write((uint)i);
            }
        }
        byte[] lblBytes = lbl.ToArray();

        // Build TXT2
        using var txt = new MemoryStream();
        using (var bw = new BinaryWriter(txt, Encoding.Unicode, leaveOpen: true))
        {
            bw.Write((uint)items.Length);
            int curOff = 4 + items.Length * 4;
            var encoded = items.Select(x => Encoding.Unicode.GetBytes(x.Text + "\0")).ToArray();
            foreach (var enc in encoded)
            {
                bw.Write((uint)curOff);
                curOff += enc.Length;
            }
            foreach (var enc in encoded) bw.Write(enc);
        }
        byte[] txtBytes = txt.ToArray();

        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
            bw.Write(Encoding.ASCII.GetBytes("MsgStdBn"));
            bw.Write((ushort)0xFEFF);
            bw.Write((ushort)0);
            bw.Write((byte)1); // UTF-16
            bw.Write((byte)3); // version 3
            bw.Write((ushort)2); // 2 sections: LBL1 + TXT2
            bw.Write((ushort)0);
            bw.Write(0u); // fileSize placeholder at offset 18
            bw.Write(new byte[10]); // pad to 32

            WriteSection(bw, "LBL1", lblBytes);
            WriteSection(bw, "TXT2", txtBytes);
        }
        byte[] result = ms.ToArray();
        BitConverter.GetBytes((uint)result.Length).CopyTo(result, 18);
        return result;
    }

    private static void WriteSection(BinaryWriter bw, string magic, byte[] body)
    {
        bw.Write(Encoding.ASCII.GetBytes(magic));
        bw.Write((uint)body.Length);
        bw.Write(new byte[8]);
        bw.Write(body);
        int pad = (16 - (body.Length % 16)) % 16;
        for (int i = 0; i < pad; i++) bw.Write((byte)0xAB);
    }
}
