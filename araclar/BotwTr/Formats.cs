// BOTW (Switch, little endian) dosya bicimleri: Yaz0, SARC, MSBT, RSTB, BFFNT (CMAP).
// Hedef: kayipsiz (lossless) acma / yeniden paketleme. Degismeyen her bayt aynen korunur.
using System.Text;

namespace BotwTr;

static class B
{
    public static ushort U16(byte[] b, int o) => (ushort)(b[o] | (b[o + 1] << 8));
    public static uint U32(byte[] b, int o) => (uint)(b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24));
    public static uint U32BE(byte[] b, int o) => (uint)((b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]);
    public static void W16(byte[] b, int o, int v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); }
    public static void W32(byte[] b, int o, uint v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); b[o + 2] = (byte)(v >> 16); b[o + 3] = (byte)(v >> 24); }
    public static void W32BE(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
    public static long AlignUp(long v, long a) => (v + a - 1) / a * a;
    public static string Magic(byte[] b, int o, int n) => o + n <= b.Length ? Encoding.ASCII.GetString(b, o, n) : "";
    public static bool Same(byte[] a, byte[] b) => a.AsSpan().SequenceEqual(b);
}

// ------------------------------------------------------------------ Yaz0
static class Yaz0
{
    public static bool Is(byte[] d) => d.Length >= 16 && d[0] == 'Y' && d[1] == 'a' && d[2] == 'z' && d[3] == '0';

    public static byte[] Decompress(byte[] s)
    {
        if (!Is(s)) return s;
        int size = (int)B.U32BE(s, 4);
        var o = new byte[size];
        int sp = 16, dp = 0, bits = 0;
        byte code = 0;
        while (dp < size)
        {
            if (bits == 0) { code = s[sp++]; bits = 8; }
            if ((code & 0x80) != 0) o[dp++] = s[sp++];
            else
            {
                int b1 = s[sp++], b2 = s[sp++];
                int back = (((b1 & 0xF) << 8) | b2) + 1;
                int n = b1 >> 4;
                n = n == 0 ? s[sp++] + 0x12 : n + 2;
                int cp = dp - back;
                if (cp < 0 || dp + n > size) throw new InvalidDataException("Yaz0 verisi bozuk");
                for (int i = 0; i < n; i++) o[dp++] = o[cp++];
            }
            code <<= 1;
            bits--;
        }
        return o;
    }

    // Gercek LZ sikistirma (hash zinciri + tek adim tembel eslesme). templateHeader: orijinal dosyanin
    // 8..16 baytlari (hizalama alani) aynen korunur.
    public static byte[] Compress(byte[] src, byte[]? templateHeader = null)
    {
        int n = src.Length;
        var ms = new MemoryStream(n / 2 + 64);
        var hdr = new byte[16];
        hdr[0] = (byte)'Y'; hdr[1] = (byte)'a'; hdr[2] = (byte)'z'; hdr[3] = (byte)'0';
        B.W32BE(hdr, 4, (uint)n);
        if (templateHeader != null && templateHeader.Length >= 16) Array.Copy(templateHeader, 8, hdr, 8, 8);
        ms.Write(hdr);

        const int HBITS = 15, HSIZE = 1 << HBITS, WIN = 0x1000, MAXLEN = 0x111, MAXCHAIN = 256;
        var head = new int[HSIZE];
        Array.Fill(head, -1);
        var prev = new int[Math.Max(n, 1)];
        int Hash(int p) => ((src[p] << 10) ^ (src[p + 1] << 5) ^ src[p + 2]) & (HSIZE - 1);
        void Insert(int p) { if (p + 2 < n) { int h = Hash(p); prev[p] = head[h]; head[h] = p; } }
        (int len, int dist) Find(int p)
        {
            if (p + 2 >= n) return (0, 0);
            int best = 0, bestDist = 0, maxLen = Math.Min(MAXLEN, n - p);
            int c = head[Hash(p)], chain = 0;
            while (c >= 0 && p - c <= WIN && chain++ < MAXCHAIN)
            {
                if (src[c + best] == src[p + best])
                {
                    int l = 0;
                    while (l < maxLen && src[c + l] == src[p + l]) l++;
                    if (l > best) { best = l; bestDist = p - c; if (l == maxLen) break; }
                }
                c = prev[c];
            }
            return best >= 3 ? (best, bestDist) : (0, 0);
        }

        var buf = new byte[24];
        int pos = 0;
        while (pos < n)
        {
            byte code = 0;
            int bl = 0;
            for (int bit = 0; bit < 8 && pos < n; bit++)
            {
                var (len, dist) = Find(pos);
                if (len >= 3 && len < MAXLEN && pos + 1 < n)
                {
                    Insert(pos);
                    var (l2, _) = Find(pos + 1);
                    if (l2 > len + 1)
                    {
                        code |= (byte)(0x80 >> bit);
                        buf[bl++] = src[pos++];
                        continue;
                    }
                    bl = EmitMatch(buf, bl, len, dist);
                    for (int k = 1; k < len; k++) Insert(pos + k);
                    pos += len;
                }
                else if (len >= 3)
                {
                    bl = EmitMatch(buf, bl, len, dist);
                    for (int k = 0; k < len; k++) Insert(pos + k);
                    pos += len;
                }
                else
                {
                    code |= (byte)(0x80 >> bit);
                    Insert(pos);
                    buf[bl++] = src[pos++];
                }
            }
            ms.WriteByte(code);
            ms.Write(buf, 0, bl);
        }
        return ms.ToArray();
    }

    static int EmitMatch(byte[] buf, int bl, int len, int dist)
    {
        int back = dist - 1;
        if (len >= 0x12)
        {
            buf[bl++] = (byte)(back >> 8);
            buf[bl++] = (byte)back;
            buf[bl++] = (byte)(len - 0x12);
        }
        else
        {
            buf[bl++] = (byte)(((len - 2) << 4) | (back >> 8));
            buf[bl++] = (byte)back;
        }
        return bl;
    }
}

// ------------------------------------------------------------------ SARC
sealed class SarcEntry
{
    public string Name = "";
    public int Node;      // SFAT sirasi
    public int Start, End; // veri bolumune gore
}

sealed class Sarc
{
    public byte[] Raw = Array.Empty<byte>();
    public int DataOffset, NodesStart;
    public List<SarcEntry> Files = new();

    public static Sarc Parse(byte[] data)
    {
        var raw = Yaz0.Decompress(data);
        if (B.Magic(raw, 0, 4) != "SARC") throw new InvalidDataException("SARC degil");
        if (raw[6] != 0xFF || raw[7] != 0xFE) throw new NotSupportedException("Big-endian SARC desteklenmiyor");
        int hdr = B.U16(raw, 4);
        var s = new Sarc { Raw = raw, DataOffset = (int)B.U32(raw, 0x0C) };
        if (B.Magic(raw, hdr, 4) != "SFAT") throw new InvalidDataException("SFAT yok");
        int nodeCount = B.U16(raw, hdr + 6);
        s.NodesStart = hdr + B.U16(raw, hdr + 4);
        int sfnt = s.NodesStart + nodeCount * 16;
        if (B.Magic(raw, sfnt, 4) != "SFNT") throw new InvalidDataException("SFNT yok");
        int names = sfnt + B.U16(raw, sfnt + 4);
        for (int i = 0; i < nodeCount; i++)
        {
            int o = s.NodesStart + i * 16;
            uint attrs = B.U32(raw, o + 4);
            string name;
            if ((attrs & 0x01000000) != 0)
            {
                int p = names + (int)(attrs & 0xFFFFFF) * 4, q = p;
                while (raw[q] != 0) q++;
                name = Encoding.UTF8.GetString(raw, p, q - p);
            }
            else name = $"0x{B.U32(raw, o):X8}";
            s.Files.Add(new SarcEntry { Name = name, Node = i, Start = (int)B.U32(raw, o + 8), End = (int)B.U32(raw, o + 12) });
        }
        return s;
    }

    public byte[] Get(string name)
    {
        var f = Files.First(x => x.Name == name);
        return Raw.AsSpan(DataOffset + f.Start, f.End - f.Start).ToArray();
    }

    static int MinConsistent(long prevEnd, long start)
    {
        for (int p = 1; p <= 0x2000; p <<= 1) if (B.AlignUp(prevEnd, p) == start) return p;
        return -1;
    }

    static int LargestConsistent(long prevEnd, long start)
    {
        int best = -1;
        for (int p = 1; p <= 0x2000; p <<= 1) if (B.AlignUp(prevEnd, p) == start) best = p;
        return best;
    }

    // Degismeyen dosyalar ve tum basliklar aynen kalir; hizalama orijinal yerlesimden cikarilir.
    public byte[] Build(IReadOnlyDictionary<string, byte[]> replace)
    {
        var order = Files.OrderBy(f => f.Start).ToList();
        var align = new Dictionary<SarcEntry, int>();
        var minA = new List<int>();
        long prevEnd = DataOffset;
        foreach (var f in order)
        {
            long s = DataOffset + f.Start;
            if (s < prevEnd) throw new InvalidDataException("SARC icinde ust uste binen dosyalar var");
            int m = MinConsistent(prevEnd, s);
            minA.Add(m);
            prevEnd = DataOffset + f.End;
        }
        int globalA = Math.Max(1, minA.Where(x => x > 0).DefaultIfEmpty(1).Max());
        bool uniform = true;
        prevEnd = DataOffset;
        foreach (var f in order)
        {
            if (B.AlignUp(prevEnd, globalA) != DataOffset + f.Start) { uniform = false; break; }
            prevEnd = DataOffset + f.End;
        }
        prevEnd = DataOffset;
        foreach (var f in order)
        {
            long s = DataOffset + f.Start;
            int a = uniform ? globalA : LargestConsistent(prevEnd, s);
            if (a <= 0)
            {
                a = 1;
                while (a < 0x2000 && s % (a * 2) == 0) a *= 2;
            }
            align[f] = a;
            prevEnd = DataOffset + f.End;
        }
        long origSize = B.U32(Raw, 8);
        long lastEnd = order.Count > 0 ? DataOffset + order[^1].End : DataOffset;
        int tailA = Math.Max(1, MinConsistent(lastEnd, origSize));

        var head = Raw.AsSpan(0, DataOffset).ToArray();
        var ms = new MemoryStream();
        ms.Write(head);
        foreach (var f in order)
        {
            var data = replace.TryGetValue(f.Name, out var r) ? r : Raw.AsSpan(DataOffset + f.Start, f.End - f.Start).ToArray();
            long pos = B.AlignUp(ms.Length, align[f]);
            while (ms.Length < pos) ms.WriteByte(0);
            long start = pos - DataOffset;
            ms.Write(data);
            long end = ms.Length - DataOffset;
            int no = NodesStart + f.Node * 16;
            B.W32(head, no + 8, (uint)start);
            B.W32(head, no + 12, (uint)end);
        }
        long total = B.AlignUp(ms.Length, tailA);
        while (ms.Length < total) ms.WriteByte(0);
        var outp = ms.ToArray();
        Array.Copy(head, outp, head.Length);
        B.W32(outp, 8, (uint)outp.Length);
        return outp;
    }
}

// ------------------------------------------------------------------ MSBT
sealed class Msbt
{
    public byte[] Raw = Array.Empty<byte>();
    int txt2Header, txt2Size, txt2PaddedEnd;
    byte padByte = 0xAB;
    public List<string> Labels = new();
    public List<string> Texts = new();
    public List<int> TrailingBytes = new(); // sonlandirmadan sonra kalan bayt sayisi (kayipsizlik kontrolu)

    public static Msbt Parse(byte[] raw)
    {
        if (B.Magic(raw, 0, 8) != "MsgStdBn") throw new InvalidDataException("MSBT degil");
        if (raw[8] != 0xFF || raw[9] != 0xFE) throw new NotSupportedException("Big-endian MSBT desteklenmiyor");
        if (raw[0x0C] != 1) throw new NotSupportedException("UTF-16 olmayan MSBT");
        var m = new Msbt { Raw = raw };
        int sections = B.U16(raw, 0x0E);
        int pos = 0x20;
        var labelOf = new Dictionary<int, string>();
        int count = -1;
        for (int s = 0; s < sections; s++)
        {
            string magic = B.Magic(raw, pos, 4);
            int size = (int)B.U32(raw, pos + 4);
            int d = pos + 16;
            int padded = (int)B.AlignUp(d + size, 16);
            if (padded > d + size && padded <= raw.Length) m.padByte = raw[d + size];
            if (magic == "LBL1")
            {
                int groups = (int)B.U32(raw, d);
                for (int g = 0; g < groups; g++)
                {
                    int cnt = (int)B.U32(raw, d + 4 + g * 8), off = (int)B.U32(raw, d + 8 + g * 8);
                    int p = d + off;
                    for (int j = 0; j < cnt; j++)
                    {
                        int len = raw[p++];
                        string lbl = Encoding.ASCII.GetString(raw, p, len);
                        p += len;
                        int idx = (int)B.U32(raw, p);
                        p += 4;
                        labelOf[idx] = lbl;
                    }
                }
            }
            else if (magic == "TXT2")
            {
                m.txt2Header = pos;
                m.txt2Size = size;
                m.txt2PaddedEnd = padded;
                count = (int)B.U32(raw, d);
                for (int i = 0; i < count; i++)
                {
                    int st = d + (int)B.U32(raw, d + 4 + i * 4);
                    int en = i + 1 < count ? d + (int)B.U32(raw, d + 8 + i * 4) : d + size;
                    m.Texts.Add(Decode(raw, st, en, out int trailing));
                    m.TrailingBytes.Add(trailing);
                }
            }
            pos = padded;
        }
        if (count < 0) throw new InvalidDataException("TXT2 yok");
        for (int i = 0; i < count; i++) m.Labels.Add(labelOf.TryGetValue(i, out var l) ? l : "#" + i);
        return m;
    }

    // Kontrol etiketleri: 0x0E grup tur boyut parametreler -> {{g:t}} veya {{g:t:HEX}}; 0x0F grup tur -> {{/g:t}}
    static string Decode(byte[] b, int st, int en, out int trailing)
    {
        var sb = new StringBuilder();
        int k = st;
        trailing = 0;
        while (k + 1 < en)
        {
            ushort ch = B.U16(b, k);
            k += 2;
            if (ch == 0) { trailing = en - k; return sb.ToString(); }
            if (ch == 0x0E)
            {
                int g = B.U16(b, k), t = B.U16(b, k + 2), ps = B.U16(b, k + 4);
                k += 6;
                sb.Append("{{").Append(g).Append(':').Append(t);
                if (ps > 0) sb.Append(':').Append(Convert.ToHexString(b, k, ps));
                sb.Append("}}");
                k += ps;
            }
            else if (ch == 0x0F)
            {
                int g = B.U16(b, k), t = B.U16(b, k + 2);
                k += 4;
                sb.Append("{{/").Append(g).Append(':').Append(t).Append("}}");
            }
            else sb.Append((char)ch);
        }
        trailing = -1; // sonlandirici bulunamadi
        return sb.ToString();
    }

    public static byte[] Encode(string s)
    {
        var ms = new MemoryStream(s.Length * 2 + 2);
        void W(int v) { ms.WriteByte((byte)v); ms.WriteByte((byte)(v >> 8)); }
        for (int i = 0; i < s.Length;)
        {
            if (s[i] == '{' && i + 1 < s.Length && s[i + 1] == '{')
            {
                int close = s.IndexOf("}}", i + 2, StringComparison.Ordinal);
                if (close < 0) throw new FormatException("Kapanmamis {{ etiketi: " + s);
                string body = s.Substring(i + 2, close - i - 2);
                if (body.StartsWith('/'))
                {
                    var p = body[1..].Split(':');
                    W(0x0F); W(int.Parse(p[0])); W(int.Parse(p[1]));
                }
                else
                {
                    var p = body.Split(':');
                    if (p.Length < 2 || p.Length > 3) throw new FormatException("Bozuk etiket {{" + body + "}}");
                    byte[] prm = p.Length == 3 ? Convert.FromHexString(p[2]) : Array.Empty<byte>();
                    W(0x0E); W(int.Parse(p[0])); W(int.Parse(p[1])); W(prm.Length);
                    ms.Write(prm);
                }
                i = close + 2;
            }
            else { W(s[i]); i++; }
        }
        W(0);
        return ms.ToArray();
    }

    public byte[] Build(IList<string> texts)
    {
        if (texts.Count != Texts.Count) throw new InvalidOperationException("Metin sayisi degisemez");
        var enc = texts.Select(Encode).ToList();
        int tableSize = 4 + 4 * enc.Count;
        int dataSize = tableSize + enc.Sum(e => e.Length);
        var txt = new byte[dataSize];
        B.W32(txt, 0, (uint)enc.Count);
        int off = tableSize;
        for (int i = 0; i < enc.Count; i++)
        {
            B.W32(txt, 4 + i * 4, (uint)off);
            Array.Copy(enc[i], 0, txt, off, enc[i].Length);
            off += enc[i].Length;
        }
        var ms = new MemoryStream(Raw.Length + 1024);
        ms.Write(Raw, 0, txt2Header);
        var sh = new byte[16];
        Array.Copy(Raw, txt2Header, sh, 0, 16);
        B.W32(sh, 4, (uint)dataSize);
        ms.Write(sh);
        ms.Write(txt);
        while (ms.Length % 16 != 0) ms.WriteByte(padByte);
        ms.Write(Raw, txt2PaddedEnd, Raw.Length - txt2PaddedEnd);
        var outp = ms.ToArray();
        B.W32(outp, 0x12, (uint)outp.Length);
        return outp;
    }
}

// ------------------------------------------------------------------ RSTB (ResourceSizeTable)
sealed class Rstb
{
    public byte[] Data = Array.Empty<byte>();
    public byte[] OrigFile = Array.Empty<byte>();
    uint ncrc, nname;

    public static Rstb Load(string path) => Load(File.ReadAllBytes(path));

    public static Rstb Load(byte[] fileBytes)
    {
        var d = Yaz0.Decompress(fileBytes);
        if (B.Magic(d, 0, 4) != "RSTB") throw new InvalidDataException("RSTB degil");
        return new Rstb { OrigFile = fileBytes, Data = d, ncrc = B.U32(d, 4), nname = B.U32(d, 8) };
    }

    // Boyut alaninin konumu; yoksa -1 (oyun boyutu dosyadan alir)
    public int Find(string name)
    {
        for (uint i = 0; i < nname; i++)
        {
            int o = (int)(12 + ncrc * 8 + i * 132);
            int z = Array.IndexOf(Data, (byte)0, o, 128);
            string n = Encoding.ASCII.GetString(Data, o, (z < 0 ? o + 128 : z) - o);
            if (n == name) return o + 128;
        }
        uint crc = Crc32.Of(Encoding.ASCII.GetBytes(name));
        uint lo = 0, hi = ncrc;
        while (lo < hi)
        {
            uint mid = (lo + hi) / 2, c = B.U32(Data, (int)(12 + mid * 8));
            if (c == crc) return (int)(12 + mid * 8 + 4);
            if (c < crc) lo = mid + 1; else hi = mid;
        }
        return -1;
    }

    public uint? Get(string name) { int o = Find(name); return o < 0 ? null : B.U32(Data, o); }
    public void Set(string name, uint v) { int o = Find(name); if (o < 0) throw new KeyNotFoundException(name); B.W32(Data, o, v); }
    public byte[] Save() => Yaz0.Compress(Data, OrigFile);
}

static class Crc32
{
    static readonly uint[] T = Enumerable.Range(0, 256).Select(i =>
    {
        uint c = (uint)i;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    public static uint Of(byte[] d)
    {
        uint c = 0xFFFFFFFF;
        foreach (var b in d) c = T[(c ^ b) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFF;
    }
}

// ------------------------------------------------------------------ BFFNT karakter haritasi (CMAP)
static class Bffnt
{
    // Yazi tipinde bulunan karakter kodlari. Switch BFFNT surumune gore 16 / 32 bit kod duzeni otomatik secilir.
    public static HashSet<int> CodePoints(byte[] f, out string info)
    {
        var set = new HashSet<int>();
        int cmaps = 0;
        string layout = "?";
        for (int o = 0; o + 24 < f.Length; o += 4)
        {
            if (f[o] != 'C' || f[o + 1] != 'M' || f[o + 2] != 'A' || f[o + 3] != 'P') continue;
            int secSize = (int)B.U32(f, o + 4);
            if (secSize < 20 || o + secSize > f.Length) continue;
            // Duzen A: u16 begin, u16 end, u16 method, u16 rsv, u32 next, veri +20
            // Duzen B: u32 begin, u32 end, u16 method, u16 rsv, u32 next, veri +24
            bool okB = B.U32(f, o + 8) <= B.U32(f, o + 12) && B.U32(f, o + 12) <= 0x10FFFF && B.U16(f, o + 16) <= 2 && B.U16(f, o + 18) == 0;
            bool okA = B.U16(f, o + 8) <= B.U16(f, o + 10) && B.U16(f, o + 12) <= 2 && B.U16(f, o + 14) == 0;
            int begin, end, method, data;
            if (okB) { begin = (int)B.U32(f, o + 8); end = (int)B.U32(f, o + 12); method = B.U16(f, o + 16); data = o + 24; layout = "u32"; }
            else if (okA) { begin = B.U16(f, o + 8); end = B.U16(f, o + 10); method = B.U16(f, o + 12); data = o + 20; layout = "u16"; }
            else continue;
            cmaps++;
            int secEnd = o + secSize;
            if (method == 0) { for (int c = begin; c <= end; c++) set.Add(c); }
            else if (method == 1)
            {
                for (int c = begin; c <= end; c++)
                {
                    int p = data + (c - begin) * 2;
                    if (p + 2 > secEnd) break;
                    if (B.U16(f, p) != 0xFFFF) set.Add(c);
                }
            }
            else
            {
                // scan: sayac + {kod, indeks} ciftleri; kodlarin artan oldugu duzen secilir
                int cnt = B.U16(f, data);
                foreach (var (h, stride, wide) in new[] { (4, 8, true), (2, 4, false), (4, 4, false), (2, 8, true) })
                {
                    var codes = new List<int>();
                    bool ok = cnt > 0;
                    for (int i = 0; i < cnt && ok; i++)
                    {
                        int p = data + h + i * stride;
                        if (p + (wide ? 4 : 2) > secEnd) { ok = false; break; }
                        int c = wide ? (int)B.U32(f, p) : B.U16(f, p);
                        if (codes.Count > 0 && c <= codes[^1]) ok = false;
                        codes.Add(c);
                    }
                    if (ok) { foreach (var c in codes) set.Add(c); break; }
                }
            }
        }
        info = $"{cmaps} CMAP ({layout})";
        return set;
    }
}
