// GDAT 묶음(넵튠 VIIR)용. 바뀐 항목만 원본 항목의 압축을 풀어 차분을 적용하고 다시 압축(zlib)해 묶음을 새로 쓴다.
// 자료: u32 항목 수, 항목마다 { u32 번호, u32 기준 수, 기준마다 {u32 묶음(0=자기 자신, 1..=extra 순서), u32 항목}, u32 차분 길이, 차분(B4K1) }
public static class KoGdat {
    class Arc { public string path; public uint[] off, len; }
    class Job { public int idx; public int[] arc, ent; public int dpos, dlen; public byte[] data; }
    static void Full(Stream s, byte[] b, int n) { int o = 0; while (o < n) { int r = s.Read(b, o, n - o); if (r <= 0) throw new IOException("archive truncated"); o += r; } }
    static FileStream Open(string p) { return new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16); }
    static Arc Load(string p) {
        using (FileStream f = Open(p)) {
            byte[] h = new byte[8]; Full(f, h, 8); if (h[0] != 'G' || h[1] != 'D' || h[2] != 'A' || h[3] != 'T') throw new IOException("bad archive");
            int n = BitConverter.ToInt32(h, 4); byte[] t = new byte[8 * n]; Full(f, t, t.Length); Arc a = new Arc(); a.path = p; a.off = new uint[n]; a.len = new uint[n];
            for (int i = 0; i < n; i++) { a.off[i] = BitConverter.ToUInt32(t, 8 * i); a.len[i] = BitConverter.ToUInt32(t, 8 * i + 4); }
            return a;
        }
    }
    static byte[] Raw(Arc a, int i) { byte[] b = new byte[a.len[i]]; using (FileStream f = Open(a.path)) { f.Position = a.off[i]; Full(f, b, b.Length); } return b; }
    static bool Bilz(byte[] r) { return r.Length >= 0x90 && r[0x80] == 'B' && r[0x81] == 'I' && r[0x82] == 'L' && r[0x83] == 'Z'; }
    static int BE(byte[] b, int o) { return b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]; }
    static void PutBE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
    static byte[] Body(byte[] r) {
        if (!Bilz(r)) return r;
        int u = BE(r, 0x84), c = BE(r, 0x88); byte[] o = new byte[u];
        if (u == c) { Buffer.BlockCopy(r, 0x90, o, 0, u); return o; }
        using (MemoryStream m = new MemoryStream(r, 0x92, c - 2)) using (System.IO.Compression.DeflateStream z = new System.IO.Compression.DeflateStream(m, System.IO.Compression.CompressionMode.Decompress)) Full(z, o, u);
        return o;
    }
    static byte[] Delta(byte[] src, byte[] d, int q, int n) {
        if (d[q] != 'B' || d[q + 1] != '4' || d[q + 2] != 'K' || d[q + 3] != '1') throw new IOException("bad delta header");
        byte[] r = new byte[BitConverter.ToUInt32(d, q + 4)]; int end = q + n, w = 0, len; q += 8;
        while (q < end) {
            byte op = d[q++];
            if (op == 'C') { int off = BitConverter.ToInt32(d, q); len = BitConverter.ToInt32(d, q + 4); q += 8; Buffer.BlockCopy(src, off, r, w, len); }
            else if (op == 'L') { len = BitConverter.ToInt32(d, q); q += 4; Buffer.BlockCopy(d, q, r, w, len); q += len; }
            else throw new IOException("bad delta op");
            w += len;
        }
        if (w != r.Length) throw new IOException("size mismatch");
        return r;
    }
    public static void Build(string basePath, string[] extra, Stream delta, string outPath) {
        byte[] d; using (MemoryStream m = new MemoryStream()) { delta.CopyTo(m); d = m.ToArray(); }
        Arc[] arcs = new Arc[1 + extra.Length]; arcs[0] = Load(basePath); for (int i = 0; i < extra.Length; i++) arcs[i + 1] = Load(extra[i]);
        int n = BitConverter.ToInt32(d, 0), p = 4; Job[] jobs = new Job[n]; Job[] at = new Job[arcs[0].off.Length];
        for (int i = 0; i < n; i++) {
            Job j = new Job(); j.idx = BitConverter.ToInt32(d, p); int k = BitConverter.ToInt32(d, p + 4); p += 8; j.arc = new int[k]; j.ent = new int[k];
            for (int x = 0; x < k; x++, p += 8) { j.arc[x] = BitConverter.ToInt32(d, p); j.ent[x] = BitConverter.ToInt32(d, p + 4); }
            j.dlen = BitConverter.ToInt32(d, p); j.dpos = p + 4; p += 4 + j.dlen; jobs[i] = j; at[j.idx] = j;
        }
        System.Threading.Tasks.ParallelOptions po = new System.Threading.Tasks.ParallelOptions(); po.MaxDegreeOfParallelism = Math.Max(1, Math.Min(12, Environment.ProcessorCount));
        System.Threading.Tasks.Parallel.For(0, n, po, delegate(int i) {
            Job j = jobs[i]; byte[] raw = Raw(arcs[0], j.idx), src;
            using (MemoryStream m = new MemoryStream()) { for (int x = 0; x < j.arc.Length; x++) { byte[] b = Body(Raw(arcs[j.arc[x]], j.ent[x])); m.Write(b, 0, b.Length); } src = m.ToArray(); }
            byte[] body = Delta(src, d, j.dpos, j.dlen); if (!Bilz(raw)) { j.data = body; return; }
            byte[] z = KoZ.Pack(body); if (z.Length >= body.Length) z = body;
            byte[] r = new byte[0x90 + z.Length]; Buffer.BlockCopy(raw, 0, r, 0, 0x90); PutBE(r, 0x84, body.Length); PutBE(r, 0x88, z.Length); Buffer.BlockCopy(z, 0, r, 0x90, z.Length); j.data = r;
        });
        int N = arcs[0].off.Length; long pos = 8 + 8L * N; byte[] head = new byte[8 + 8 * N]; head[0] = (byte)'G'; head[1] = (byte)'D'; head[2] = (byte)'A'; head[3] = (byte)'T'; Buffer.BlockCopy(BitConverter.GetBytes(N), 0, head, 4, 4);
        for (int i = 0; i < N; i++) {
            uint len = at[i] != null ? (uint)at[i].data.Length : arcs[0].len[i]; if (pos + len >= int.MaxValue) throw new IOException("archive too large");
            Buffer.BlockCopy(BitConverter.GetBytes((uint)pos), 0, head, 8 + 8 * i, 4); Buffer.BlockCopy(BitConverter.GetBytes(len), 0, head, 12 + 8 * i, 4); pos += len;
        }
        byte[] buf = new byte[1 << 20];
        using (FileStream f = new FileStream(basePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
        using (FileStream o = new FileStream(outPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 20)) {
            o.Write(head, 0, head.Length);
            for (int i = 0; i < N; i++) {
                if (at[i] != null) { o.Write(at[i].data, 0, at[i].data.Length); continue; }
                f.Position = arcs[0].off[i]; long left = arcs[0].len[i];
                while (left > 0) { int c = (int)Math.Min(buf.Length, left); Full(f, buf, c); o.Write(buf, 0, c); left -= c; }
            }
        }
    }
}
// 어느 PC에서나 같은 결과가 나오는 zlib 압축기(윈도 판마다 결과가 다를 수 있는 .NET 압축기를 쓰지 않는다)
public static class KoZ {
    static readonly int[] LB = { 3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258 }, LE = { 0,0,0,0,0,0,0,0,1,1,1,1,2,2,2,2,3,3,3,3,4,4,4,4,5,5,5,5,0 };
    static readonly int[] DB = { 1,2,3,4,5,7,9,13,17,25,33,49,65,97,129,193,257,385,513,769,1025,1537,2049,3073,4097,6145,8193,12289,16385,24577 }, DE = { 0,0,0,0,1,1,2,2,3,3,4,4,5,5,6,6,7,7,8,8,9,9,10,10,11,11,12,12,13,13 };
    static readonly int[] ORD = { 16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15 };
    class Bits {
        public byte[] b = new byte[1 << 16]; public int n; ulong acc; int k;
        public void Byte(int v) { if (n == b.Length) Array.Resize(ref b, n * 2); b[n++] = (byte)v; }
        public void Put(int v, int c) { acc |= (ulong)(uint)v << k; k += c; while (k >= 8) { Byte((int)(acc & 255)); acc >>= 8; k -= 8; } }
        public void Flush() { if (k > 0) { Byte((int)(acc & 255)); acc = 0; k = 0; } }
    }
    static int Code(int[] tab, int v) { int lo = 0, hi = tab.Length - 1; while (lo < hi) { int m = (lo + hi + 1) >> 1; if (tab[m] <= v) lo = m; else hi = m - 1; } return lo; }
    // 허프만 부호 길이(최대 max)와 뒤집은 부호값
    static int[] Lengths(int[] freq, int max) {
        int n = freq.Length, c = 0; foreach (int f in freq) if (f > 0) c++;
        for (int i = 0; c < 2; i++) if (freq[i] == 0) { freq[i] = 1; c++; }
        long[] key = new long[c]; int w = 0; for (int i = 0; i < n; i++) if (freq[i] > 0) key[w++] = (long)freq[i] * 65536 + i;
        Array.Sort(key);
        long[] sum = new long[2 * c]; int[] par = new int[2 * c]; for (int i = 0; i < c; i++) sum[i] = key[i] >> 16;
        int a = 0, q = c, e = c;
        for (; e < 2 * c - 1; e++) { long s = 0; for (int t = 0; t < 2; t++) { int x = (a < c && (q >= e || sum[a] <= sum[q])) ? a++ : q++; par[x] = e; s += sum[x]; } sum[e] = s; }
        int[] dep = new int[2 * c], num = new int[64]; for (int i = 2 * c - 3; i >= 0; i--) { dep[i] = dep[par[i]] + 1; if (i < c) num[Math.Min(dep[i], max)]++; }
        long total = 0; for (int i = 1; i <= max; i++) total += (long)num[i] << (max - i);
        while (total > (1L << max)) { num[max]--; for (int i = max - 1; i > 0; i--) if (num[i] > 0) { num[i]--; num[i + 1] += 2; break; } total--; }
        int[] len = new int[n]; w = 0; for (int l = max; l > 0; l--) for (int i = 0; i < num[l]; i++) len[(int)(key[w++] & 65535)] = l;
        return len;
    }
    static int[] Codes(int[] len) {
        int[] cnt = new int[17], next = new int[17], r = new int[len.Length]; foreach (int l in len) if (l > 0) cnt[l]++;
        int code = 0; for (int i = 1; i <= 16; i++) { code = (code + cnt[i - 1]) << 1; next[i] = code; }
        for (int i = 0; i < len.Length; i++) if (len[i] > 0) { int v = next[len[i]]++, x = 0; for (int k = 0; k < len[i]; k++) { x = x << 1 | (v & 1); v >>= 1; } r[i] = x; }
        return r;
    }
    static void Block(Bits o, int[] tok, int n, bool last) {
        int[] lf = new int[286], df = new int[30]; lf[256] = 1;
        for (int i = 0; i < n; i++) { int t = tok[i]; if (t < 256) lf[t]++; else { lf[257 + Code(LB, t >> 16)]++; df[Code(DB, t & 65535)]++; } }
        int[] ll = Lengths(lf, 15), dl = Lengths(df, 15), lc = Codes(ll), dc = Codes(dl); int nl = 286, nd = 30; while (nl > 257 && ll[nl - 1] == 0) nl--; while (nd > 1 && dl[nd - 1] == 0) nd--;
        int[] all = new int[nl + nd]; Array.Copy(ll, all, nl); Array.Copy(dl, 0, all, nl, nd);
        int[] rs = new int[all.Length], rx = new int[all.Length], cf = new int[19]; int m = 0;
        for (int i = 0; i < all.Length; ) {
            int run = 1; while (i + run < all.Length && all[i + run] == all[i]) run++;
            if (all[i] == 0 && run >= 3) { run = Math.Min(run, 138); rs[m] = run < 11 ? 17 : 18; rx[m] = run < 11 ? run - 3 : run - 11; }
            else if (i > 0 && all[i] == all[i - 1] && run >= 3) { run = Math.Min(run, 6); rs[m] = 16; rx[m] = run - 3; }
            else { run = 1; rs[m] = all[i]; }
            cf[rs[m++]]++; i += run;
        }
        int[] cl = Lengths(cf, 7), cc = Codes(cl); int nc = 19; while (nc > 4 && cl[ORD[nc - 1]] == 0) nc--;
        o.Put(last ? 1 : 0, 1); o.Put(2, 2); o.Put(nl - 257, 5); o.Put(nd - 1, 5); o.Put(nc - 4, 4); for (int i = 0; i < nc; i++) o.Put(cl[ORD[i]], 3);
        for (int i = 0; i < m; i++) { o.Put(cc[rs[i]], cl[rs[i]]); if (rs[i] == 16) o.Put(rx[i], 2); else if (rs[i] == 17) o.Put(rx[i], 3); else if (rs[i] == 18) o.Put(rx[i], 7); }
        for (int i = 0; i < n; i++) {
            int t = tok[i]; if (t < 256) { o.Put(lc[t], ll[t]); continue; }
            int L = t >> 16, D = t & 65535, a = Code(LB, L), b = Code(DB, D); o.Put(lc[257 + a], ll[257 + a]); o.Put(L - LB[a], LE[a]); o.Put(dc[b], dl[b]); o.Put(D - DB[b], DE[b]);
        }
        o.Put(lc[256], ll[256]);
    }
    static int Find(byte[] a, int i, int[] head, int[] prev, int chain, out int dist) {
        int best = 2, max = Math.Min(258, a.Length - i); dist = 0; if (max < 3) return 0;
        int h = (int)(((uint)(a[i] | a[i + 1] << 8 | a[i + 2] << 16) * 2654435761u) >> 17), j = head[h];
        while (j >= 0 && i - j <= 32768 && chain-- > 0) {
            if (a[j + best] == a[i + best] && a[j] == a[i]) { int k = 0; while (k < max && a[j + k] == a[i + k]) k++; if (k > best) { best = k; dist = i - j; if (k == max) break; } }
            int x = prev[j & 32767]; if (x >= j) break; j = x;
        }
        return dist > 0 ? best : 0;
    }
    static void Add(byte[] a, int i, int[] head, int[] prev) { if (i + 3 > a.Length) return; int h = (int)(((uint)(a[i] | a[i + 1] << 8 | a[i + 2] << 16) * 2654435761u) >> 17); prev[i & 32767] = head[h]; head[h] = i; }
    public static byte[] Pack(byte[] a) {
        Bits o = new Bits(); o.Byte(0x78); o.Byte(0xDA); int[] head = new int[32768], prev = new int[32768], tok = new int[40000]; for (int t = 0; t < 32768; t++) { head[t] = -1; prev[t] = -1; }
        int i = 0, n = 0, dist, d2;
        while (i < a.Length) {
            int L = Find(a, i, head, prev, 256, out dist); Add(a, i, head, prev);
            while (L > 0 && L < 64 && i + 1 < a.Length) { int M = Find(a, i + 1, head, prev, 128, out d2); if (M <= L) break; tok[n++] = a[i++]; Add(a, i, head, prev); L = M; dist = d2; }
            if (L == 0 || (L == 3 && dist > 8192)) tok[n++] = a[i++];
            else { tok[n++] = L << 16 | dist; for (int k = 1; k < L; k++) Add(a, i + k, head, prev); i += L; }
            if (n >= 32768) { Block(o, tok, n, false); n = 0; }
        }
        Block(o, tok, n, true); o.Flush(); uint s1 = 1, s2 = 0; for (int t = 0; t < a.Length; ) { int e = Math.Min(a.Length, t + 3800); for (; t < e; t++) { s1 += a[t]; s2 += s1; } s1 %= 65521; s2 %= 65521; }
        uint ad = s2 << 16 | s1; o.Byte((int)(ad >> 24)); o.Byte((int)(ad >> 16) & 255); o.Byte((int)(ad >> 8) & 255); o.Byte((int)ad & 255); Array.Resize(ref o.b, o.n); return o.b;
    }
}
// 다시 압축한 동영상용. 새 파일을 압축한 뒤 원본과 XOR한 자료라 내 PC의 원본이 있어야만 복원된다.
public static class KoXor {
    class S : Stream {
        Stream s; byte[] k; long p; public S(Stream s, byte[] k) { this.s = s; this.k = k; }
        public override int Read(byte[] b, int o, int n) { int r = s.Read(b, o, n); int q = (int)(p % k.Length); for (int i = 0; i < r; i++) { b[o + i] ^= k[q]; if (++q == k.Length) q = 0; } p += r; return r; }
        public override bool CanRead { get { return true; } } public override bool CanSeek { get { return false; } } public override bool CanWrite { get { return false; } }
        public override long Length { get { throw new NotSupportedException(); } } public override long Position { get { return p; } set { throw new NotSupportedException(); } }
        public override void Flush() { } public override long Seek(long a, SeekOrigin b) { throw new NotSupportedException(); } public override void SetLength(long v) { throw new NotSupportedException(); } public override void Write(byte[] b, int o, int n) { throw new NotSupportedException(); }
    }
    public static void Build(string basePath, Stream d, string outPath) {
        byte[] key = File.ReadAllBytes(basePath);
        using (System.IO.Compression.DeflateStream z = new System.IO.Compression.DeflateStream(new S(d, key), System.IO.Compression.CompressionMode.Decompress))
        using (FileStream o = new FileStream(outPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 20)) z.CopyTo(o, 1 << 20);
    }
}
