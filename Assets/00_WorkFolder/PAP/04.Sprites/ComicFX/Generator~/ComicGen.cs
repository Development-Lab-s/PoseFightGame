using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

// Generates the comic VFX textures.
// Textures meant for the dissolve shader store an "erosion" value in alpha:
// 0 = empty, small = disappears first, 1 = disappears last.
public static class ComicGen
{
    static string Out;

    public static void Run(string outDir)
    {
        Out = outDir;
        Directory.CreateDirectory(outDir);
        for (int i = 0; i < 3; i++) Smoke(i);
        for (int i = 0; i < 2; i++) Fire(i);
        Swoosh();
        Sparkle();
        Ray();
        for (int i = 0; i < 2; i++) Ink(i);
        for (int i = 0; i < 3; i++) Shard(i);
        Fleck();
        Words();
        Stamp();
        Star();
    }

    // Black slanted score box with a dark drop shadow. Plain alpha.
    static void Stamp()
    {
        const int W = 1024, H = 256;
        var rng = new Random(11);
        Func<float, float, PointF[]> box = (ox, oy) => new[]
        {
            new PointF(70 + ox, 30 + oy), new PointF(1000 + ox, 18 + oy), new PointF(960 + ox, 214 + oy), new PointF(24 + ox, 232 + oy)
        };
        var shadow = Mask(W, H, g => { using (var b = new SolidBrush(Color.Black)) g.FillPolygon(b, box(14, 14)); });
        var main = Mask(W, H, g => { using (var b = new SolidBrush(Color.Black)) g.FillPolygon(b, box(0, 0)); });
        var img = new Img(W, H);
        Color ink = Color.FromArgb(8, 6, 10), shade = Color.FromArgb(40, 30, 50);
        for (int i = 0; i < W * H; i++)
        {
            float m = main[i], s = shadow[i] * .55f;
            if (m <= 0 && s <= 0) continue;
            float a = m + s * (1 - m);
            Color c = Mix(shade, ink, a > 0 ? m / a : 0);
            img.Set(i % W, i / W, c, a);
        }
        img.Bleed();
        img.Save("stamp_box");
    }

    // White lopsided comic burst (uneven spikes) with a thick dark rim; tinted per judgement. Plain alpha.
    static void Star()
    {
        const int S = 128;
        const int Spikes = 9;
        var rng = new Random(23);
        var pts = new PointF[Spikes * 2];
        for (int i = 0; i < pts.Length; i++)
        {
            double a = -Math.PI / 2 + i * Math.PI / Spikes + (rng.NextDouble() - .5) * .22;
            float r = (i & 1) == 0 ? S * (float)(.37 + rng.NextDouble() * .1) : S * (float)(.24 + rng.NextDouble() * .04);
            pts[i] = new PointF(S * .5f + (float)Math.Cos(a) * r, S * .5f + (float)Math.Sin(a) * r);
        }
        var fill = Mask(S, S, g => { using (var b = new SolidBrush(Color.Black)) g.FillPolygon(b, pts); });
        var rim = Mask(S, S, g =>
        {
            using (var b = new SolidBrush(Color.Black)) g.FillPolygon(b, pts);
            using (var pen = new Pen(Color.Black, 9) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, pts);
        });
        var img = new Img(S, S);
        for (int i = 0; i < S * S; i++)
        {
            if (rim[i] <= 0) continue;
            img.Set(i % S, i / S, Mix(Color.FromArgb(20, 14, 30), Color.White, fill[i]), rim[i]);
        }
        img.Bleed();
        img.Save("star");
    }

    // ------------------------------------------------------------------ noise
    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + s * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xffffff) / 16777215f;
        }
    }

    static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static float Smooth(float e0, float e1, float x) { float t = Clamp01((x - e0) / (e1 - e0)); return t * t * (3 - 2 * t); }

    static float VNoise(float x, float y, int s)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
        return Lerp(Lerp(a, b, fx), Lerp(c, d, fx), fy);
    }

    static float Fbm(float x, float y, int s)
    {
        float v = 0, a = .5f;
        for (int o = 0; o < 4; o++) { v += a * VNoise(x, y, s + o * 17); x *= 2.03f; y *= 2.03f; a *= .5f; }
        return v / .9375f;
    }

    // ------------------------------------------------------------------ pixel buffer
    class Img
    {
        public int W, H;
        public float[] R, G, B, A;
        public Img(int w, int h) { W = w; H = h; R = new float[w * h]; G = new float[w * h]; B = new float[w * h]; A = new float[w * h]; }
        public void Set(int x, int y, Color c, float a) { int i = y * W + x; R[i] = c.R / 255f; G[i] = c.G / 255f; B[i] = c.B / 255f; A[i] = Clamp01(a); }

        public void Save(string name)
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var bytes = new byte[W * H * 4];
            for (int i = 0; i < W * H; i++)
            {
                bytes[i * 4 + 0] = (byte)(Clamp01(B[i]) * 255 + .5f);
                bytes[i * 4 + 1] = (byte)(Clamp01(G[i]) * 255 + .5f);
                bytes[i * 4 + 2] = (byte)(Clamp01(R[i]) * 255 + .5f);
                bytes[i * 4 + 3] = (byte)(Clamp01(A[i]) * 255 + .5f);
            }
            for (int y = 0; y < H; y++) Marshal.Copy(bytes, y * W * 4, data.Scan0 + y * data.Stride, W * 4);
            bmp.UnlockBits(data);
            bmp.Save(Path.Combine(Out, name + ".png"), ImageFormat.Png);
            bmp.Dispose();
        }

        // Fill colour of transparent pixels from the nearest opaque neighbour so bilinear filtering has no dark fringe.
        public void Bleed()
        {
            var filled = new bool[W * H];
            for (int i = 0; i < W * H; i++) filled[i] = A[i] > 0.001f;
            for (int pass = 0; pass < 8; pass++)
            {
                var next = (bool[])filled.Clone();
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (filled[i]) continue;
                        float r = 0, g = 0, b = 0; int n = 0;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                                int j = ny * W + nx;
                                if (!filled[j]) continue;
                                r += R[j]; g += G[j]; b += B[j]; n++;
                            }
                        if (n > 0) { R[i] = r / n; G[i] = g / n; B[i] = b / n; next[i] = true; }
                    }
                filled = next;
            }
        }
    }

    // GDI+ coverage mask (antialiased), returned as 0..1 per pixel.
    static float[] Mask(int w, int h, Action<Graphics> draw)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            draw(g);
        }
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var bytes = new byte[data.Stride * h];
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        bmp.UnlockBits(data);
        bmp.Dispose();
        var m = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                m[y * w + x] = bytes[y * data.Stride + x * 4 + 3] / 255f;
        return m;
    }

    // ------------------------------------------------------------------ blobs (smoke / fire)
    // Each lobe: x, y, r in pixels. depth = r - distance (positive inside), union = max.
    static float LobeDepth(List<float[]> lobes, float x, float y, out int which)
    {
        float best = -1e9f; which = -1;
        for (int i = 0; i < lobes.Count; i++)
        {
            var c = lobes[i];
            float dx = x - c[0], dy = y - c[1];
            float d = c[2] - (float)Math.Sqrt(dx * dx + dy * dy);
            if (d > best) { best = d; which = i; }
        }
        return best;
    }

    static List<float[]> Cluster(Random rng, int size, int count, float spread, float rMin, float rMax, int detached)
    {
        var lobes = new List<float[]>();
        float cx = size * .5f, cy = size * .54f;
        lobes.Add(new[] { cx, cy, rMax * size });
        for (int i = 1; i < count; i++)
        {
            double a = rng.NextDouble() * Math.PI * 2;
            float d = (float)(spread * size * (.35 + .65 * rng.NextDouble()));
            float r = (float)(rMin + (rMax - rMin) * rng.NextDouble()) * size;
            lobes.Add(new[] { cx + (float)Math.Cos(a) * d, cy + (float)Math.Sin(a) * d * .8f, r });
        }
        for (int i = 0; i < detached; i++)
        {
            double a = rng.NextDouble() * Math.PI * 2;
            float d = (float)(spread * size * (1.25 + .35 * rng.NextDouble()));
            float r = (float)(.025 + .03 * rng.NextDouble()) * size;
            lobes.Add(new[] { cx + (float)Math.Cos(a) * d, cy + (float)Math.Sin(a) * d * .8f, r });
        }
        return lobes;
    }

    static void Smoke(int variant)
    {
        const int S = 512;
        var rng = new Random(100 + variant * 31);
        var lobes = Cluster(rng, S, 9 + variant * 2, .2f, .09f, .17f, 4);
        var img = new Img(S, S);
        Color lit = Color.FromArgb(255, 255, 255), mid = Color.FromArgb(226, 225, 238), deep = Color.FromArgb(196, 194, 216);
        float lx = -.62f, ly = -.78f;
        float maxDepth = .17f * S;
        int seed = 500 + variant;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float wx = x + (Fbm(x * .018f, y * .018f, seed) - .5f) * 26f;
                float wy = y + (Fbm(x * .018f + 40, y * .018f, seed) - .5f) * 26f;
                int which;
                float depth = LobeDepth(lobes, wx, wy, out which);
                float cover = Clamp01(depth + .5f);
                if (cover <= 0) continue;
                var c = lobes[which];
                float nx = (wx - c[0]) / c[2], ny = (wy - c[1]) / c[2];
                float lambert = nx * lx + ny * ly + (Fbm(x * .03f, y * .03f, seed + 9) - .5f) * .35f;
                Color col = lambert > -.18f ? lit : lambert > -.62f ? mid : deep;
                float erosion = Clamp01(depth / maxDepth) * .75f + Fbm(x * .02f, y * .02f, seed + 3) * .45f - .1f;
                img.Set(x, y, col, cover * Lerp(.06f, 1f, Clamp01(erosion)));
            }
        img.Bleed();
        img.Save("smoke_" + variant);
    }

    static float CapsuleDepth(float px, float py, float ax, float ay, float bx, float by, float r0)
    {
        float vx = bx - ax, vy = by - ay;
        float t = Clamp01(((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy));
        float qx = ax + vx * t - px, qy = ay + vy * t - py;
        float r = r0 * (float)Math.Pow(1 - t, .85);
        return r - (float)Math.Sqrt(qx * qx + qy * qy);
    }

    static void Fire(int variant)
    {
        const int S = 512;
        var rng = new Random(300 + variant * 17);
        var lobes = Cluster(rng, S, 14, .17f, .06f, .14f, 7);
        int tongues = 7;
        var tongue = new float[tongues * 3];
        for (int i = 0; i < tongues; i++)
        {
            double a = (i + rng.NextDouble() * .6) * Math.PI * 2 / tongues;
            float len = (float)(.3 + .17 * rng.NextDouble()) * S;
            tongue[i * 3] = (float)Math.Cos(a) * len; tongue[i * 3 + 1] = (float)Math.Sin(a) * len * .85f;
            tongue[i * 3 + 2] = (float)(.07 + .04 * rng.NextDouble()) * S;
        }
        var img = new Img(S, S);
        Color rim = Color.FromArgb(232, 62, 18), orange = Color.FromArgb(255, 132, 22), yellow = Color.FromArgb(255, 206, 46), core = Color.FromArgb(255, 249, 214);
        float maxDepth = .14f * S;
        int seed = 900 + variant;
        float cx = S * .5f, cy = S * .54f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float wx = x + (Fbm(x * .03f, y * .03f, seed) - .5f) * 34f;
                float wy = y + (Fbm(x * .03f + 70, y * .03f, seed) - .5f) * 34f;
                int which;
                float depth = LobeDepth(lobes, wx, wy, out which);
                for (int i = 0; i < tongues; i++)
                    depth = Math.Max(depth, CapsuleDepth(wx, wy, cx, cy, cx + tongue[i * 3], cy + tongue[i * 3 + 1], tongue[i * 3 + 2]));
                float cover = Clamp01(depth + .5f);
                if (cover <= 0) continue;
                float dn = Clamp01(depth / maxDepth) + (Fbm(x * .05f, y * .05f, seed + 5) - .5f) * .35f;
                Color col = dn < .12f ? rim : dn < .3f ? orange : dn < .55f ? yellow : core;
                float erosion = Clamp01(depth / maxDepth) * .7f + Fbm(x * .035f, y * .035f, seed + 8) * .5f - .1f;
                img.Set(x, y, col, cover * Lerp(.06f, 1f, Clamp01(erosion)));
            }
        img.Bleed();
        img.Save("fire_" + variant);
    }

    // Curling flame arc, head on the right. Erodes from the tail.
    static void Swoosh()
    {
        const int W = 1024, H = 512;
        var img = new Img(W, H);
        float cx = 512, cy = 600, radius = 380;
        float a0 = (float)(Math.PI * 1.13), a1 = (float)(Math.PI * 1.9);
        Color core = Color.FromArgb(255, 246, 226), outer = Color.FromArgb(255, 112, 44), rim = Color.FromArgb(196, 34, 18), inner = Color.FromArgb(255, 170, 70);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = x - cx, dy = y - cy;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float ang = (float)Math.Atan2(dy, dx);
                if (ang < 0) ang += (float)(Math.PI * 2);
                float t = (ang - a0) / (a1 - a0);
                if (t < -.05f || t > 1.05f) continue;
                float tc = Clamp01(t);
                float hw = 150f * (float)Math.Pow(Math.Sin(Math.PI * Clamp01(tc * .92f + .04f)), .55) * (.25f + .75f * tc);
                float noise = (Fbm(x * .02f, y * .02f, 77) - .5f) * 50f;
                float s = (d - radius - 18f * (float)Math.Sin(tc * Math.PI)) / Math.Max(hw, 1f);
                float edge = 1f + (s > 0 ? noise / Math.Max(hw, 1f) : noise * .3f / Math.Max(hw, 1f));
                float cover = Clamp01((edge - Math.Abs(s)) * hw * .9f);
                if (cover <= 0) continue;
                Color col = s > .78f ? rim : s > .3f ? outer : s < -.82f ? inner : core;
                float erosion = tc * .8f + (1 - Math.Abs(s)) * .15f + (Fbm(x * .03f, y * .03f, 79) - .5f) * .3f;
                img.Set(x, y, col, cover * Lerp(.06f, 1f, Clamp01(erosion)));
            }
        img.Bleed();
        img.Save("swoosh");
    }

    // Four-point twinkle: cream body, yellow outline, soft glow. Plain alpha (no dissolve).
    static void Sparkle()
    {
        const int S = 256;
        var img = new Img(S, S);
        Color cream = Color.FromArgb(255, 252, 222), line = Color.FromArgb(255, 220, 30), glow = Color.FromArgb(255, 214, 40);
        float R = S * .42f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float px = Math.Abs(x + .5f - S * .5f) / R, py = Math.Abs(y + .5f - S * .5f) / R;
                float f = (float)(Math.Sqrt(px) + Math.Sqrt(py));
                float aa = 1.6f / R;
                if (f < 1f)
                {
                    float inside = Clamp01((1f - f) / aa);
                    Color col = f > .8f ? line : cream;
                    float hot = Smooth(.35f, 0f, f);
                    img.Set(x, y, Mix(col, Color.White, hot), 1f);
                    if (inside < 1) img.A[y * S + x] = Lerp(GlowA(f), 1f, inside);
                }
                else
                {
                    img.Set(x, y, glow, GlowA(f));
                }
            }
        img.Save("sparkle");
    }

    static float GlowA(float f) { return .55f * (float)Math.Exp(-(f - 1f) * 4.5f) * Clamp01((1.9f - f) / .4f); }

    static Color Mix(Color a, Color b, float t)
    {
        return Color.FromArgb((int)Lerp(a.R, b.R, t), (int)Lerp(a.G, b.G, t), (int)Lerp(a.B, b.B, t));
    }

    // Thin lens streak, plain alpha.
    static void Ray()
    {
        const int W = 512, H = 64;
        var img = new Img(W, H);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + .5f) / W;
                float taper = (float)Math.Pow(Math.Sin(Math.PI * u), .7);
                float dy = Math.Abs(y + .5f - H * .5f);
                float coreW = 2.2f * taper + .3f, glowW = 11f * taper + .5f;
                float coreA = (float)Math.Exp(-(dy * dy) / (2 * coreW * coreW));
                float glowA = .6f * (float)Math.Exp(-(dy * dy) / (2 * glowW * glowW)) * taper;
                float a = Math.Max(coreA * taper, glowA);
                img.Set(x, y, Mix(Color.FromArgb(255, 222, 60), Color.White, Clamp01(coreA * 1.4f)), a);
            }
        img.Save("ray");
    }

    // ------------------------------------------------------------------ brush strokes
    static PointF[] Spline(PointF[] pts, int perSeg)
    {
        var res = new List<PointF>();
        for (int i = 0; i < pts.Length - 1; i++)
        {
            PointF p0 = pts[Math.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.Min(i + 2, pts.Length - 1)];
            for (int k = 0; k < perSeg; k++)
            {
                float t = (float)k / perSeg, t2 = t * t, t3 = t2 * t;
                res.Add(new PointF(
                    .5f * (2 * p1.X + (-p0.X + p2.X) * t + (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2 + (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * t3),
                    .5f * (2 * p1.Y + (-p0.Y + p2.Y) * t + (2 * p0.Y - 5 * p1.Y + 4 * p2.Y - p3.Y) * t2 + (-p0.Y + 3 * p1.Y - 3 * p2.Y + p3.Y) * t3)));
            }
        }
        res.Add(pts[pts.Length - 1]);
        return res.ToArray();
    }

    // Tapered brush polygon. width(t) from the profile; jitter roughens the edge.
    static PointF[] Brush(PointF[] centre, Func<float, float> width, Random rng, float jitter)
    {
        int n = centre.Length;
        var left = new PointF[n]; var right = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            PointF a = centre[Math.Max(i - 1, 0)], b = centre[Math.Min(i + 1, n - 1)];
            float tx = b.X - a.X, ty = b.Y - a.Y, len = (float)Math.Sqrt(tx * tx + ty * ty);
            if (len < 1e-4f) len = 1;
            float nx = -ty / len, ny = tx / len;
            float w = width((float)i / (n - 1)) * .5f;
            float jl = (float)(rng.NextDouble() - .5) * jitter, jr = (float)(rng.NextDouble() - .5) * jitter;
            left[i] = new PointF(centre[i].X + nx * (w + jl), centre[i].Y + ny * (w + jl));
            right[i] = new PointF(centre[i].X - nx * (w + jr), centre[i].Y - ny * (w + jr));
        }
        var poly = new List<PointF>(left);
        for (int i = n - 1; i >= 0; i--) poly.Add(right[i]);
        return poly.ToArray();
    }

    // Blunt angled start, sharp tip.
    static float Nail(float t) { return t < .12f ? Lerp(.7f, 1f, t / .12f) : (float)Math.Pow(1 - (t - .12f) / .88f, .75); }
    static float Lens(float t) { return (float)Math.Pow(Math.Sin(Math.PI * t), .6); }

    static void Ink(int variant)
    {
        const int W = 1024, H = 512;
        var rng = new Random(40 + variant * 13);
        float cx = W * .5f, cy = H * .5f;
        var mask = Mask(W, H, g =>
        {
            using (var brush = new SolidBrush(Color.Black))
            {
                int strokes = 5 + variant;
                for (int s = 0; s < strokes; s++)
                {
                    float rx = W * (.4f + (float)rng.NextDouble() * .07f), ry = H * (.36f + (float)rng.NextDouble() * .09f);
                    float rot = (float)((rng.NextDouble() - .5) * .14);
                    float start = (float)(rng.NextDouble() * Math.PI * 2), sweep = (float)(Math.PI * (1.1 + rng.NextDouble() * .9));
                    float drift = (float)((rng.NextDouble() - .5) * .14);
                    float ox = (float)((rng.NextDouble() - .5) * 26), oy = (float)((rng.NextDouble() - .5) * 18);
                    float maxW = (float)(7 + rng.NextDouble() * (s < 2 ? 22 : 11));
                    int n = 90;
                    var pts = new PointF[n];
                    for (int i = 0; i < n; i++)
                    {
                        float t = (float)i / (n - 1), a = start + sweep * t, k = 1 + drift * t;
                        float ex = (float)Math.Cos(a) * rx * k, ey = (float)Math.Sin(a) * ry * k;
                        pts[i] = new PointF(cx + ox + ex * (float)Math.Cos(rot) - ey * (float)Math.Sin(rot),
                            cy + oy + ex * (float)Math.Sin(rot) + ey * (float)Math.Cos(rot));
                    }
                    g.FillPolygon(brush, Brush(pts, t => maxW * Lens(t) * (.6f + .4f * (float)Math.Sin(t * 9 + s)), rng, .8f));
                }
            }
        });
        var img = new Img(W, H);
        Color ink = Color.FromArgb(18, 10, 24);
        float a0 = (float)(rng.NextDouble() * Math.PI * 2);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float m = mask[y * W + x];
                if (m <= 0) continue;
                float ang = (float)Math.Atan2((y - cy) / H, (x - cx) / W) - a0;
                float sweep = (float)((ang / (Math.PI * 2)) % 1.0); if (sweep < 0) sweep += 1;
                float erosion = .1f + .8f * sweep + (Fbm(x * .02f, y * .02f, 61) - .5f) * .15f;
                img.Set(x, y, ink, m * Clamp01(erosion));
            }
        img.Bleed();
        img.Save("ink_" + variant);
    }

    // Black splinter, tip at the top. Erodes from the tip.
    static void Shard(int variant)
    {
        const int W = 256, H = 512;
        var rng = new Random(70 + variant * 5);
        var mask = Mask(W, H, g =>
        {
            var pts = new List<PointF>();
            float baseW = 130 + variant * 30;
            float bend = (float)((rng.NextDouble() - .5) * 60);
            int steps = 5;
            // left edge up to the tip, then right edge down, with jagged notches
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float w = baseW * (1 - t) * (1 - t * .1f);
                float x = W * .5f + bend * t * t - w * .5f;
                float y = H * .96f - t * H * .92f;
                pts.Add(new PointF(x, y));
                if (i < steps && i % 2 == 0) pts.Add(new PointF(x + w * .45f, y - H * .05f));
            }
            for (int i = steps; i >= 0; i--)
            {
                float t = (float)i / steps;
                float w = baseW * (1 - t) * (1 - t * .1f);
                float x = W * .5f + bend * t * t + w * .5f;
                float y = H * .96f - t * H * .92f + 12;
                pts.Add(new PointF(x, y));
                if (i > 0 && i % 2 == 1) pts.Add(new PointF(x - w * .4f, y + H * .04f));
            }
            using (var brush = new SolidBrush(Color.Black)) g.FillPolygon(brush, pts.ToArray());
        });
        var img = new Img(W, H);
        Color ink = Color.FromArgb(16, 8, 22);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float m = mask[y * W + x];
                if (m <= 0) continue;
                img.Set(x, y, ink, m * Lerp(.06f, 1f, Clamp01((float)y / H * 1.1f)));
            }
        img.Bleed();
        img.Save("shard_" + variant);
    }

    static void Fleck()
    {
        const int S = 128;
        var img = new Img(S, S);
        Color core = Color.FromArgb(255, 252, 226), rim = Color.FromArgb(255, 140, 36);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float px = Math.Abs(x + .5f - S * .5f) / (S * .2f), py = Math.Abs(y + .5f - S * .5f) / (S * .48f);
                float f = px + py;
                float cover = Clamp01((1 - f) * S * .2f);
                if (cover <= 0) continue;
                img.Set(x, y, f < .5f ? core : rim, cover * Lerp(.1f, 1f, 1 - f));
            }
        img.Bleed();
        img.Save("fleck");
    }

    // ------------------------------------------------------------------ onomatopoeia
    // Glyph strokes in a unit box (y down). Each stroke: centre points; flag 'tick' for short dakuten marks.
    class Stroke { public PointF[] P; public float W; public bool Lens; public Stroke(float w, bool lens, params float[] xy) { W = w; Lens = lens; P = new PointF[xy.Length / 2]; for (int i = 0; i < P.Length; i++) P[i] = new PointF(xy[i * 2], xy[i * 2 + 1]); } }

    static Stroke[] Dakuten()
    {
        return new[] { new Stroke(.12f, false, .74f, .0f, .8f, .2f), new Stroke(.12f, false, .9f, -.02f, .96f, .17f) };
    }

    static Stroke[] Glyph(char c)
    {
        var list = new List<Stroke>();
        switch (c)
        {
            case 'ド':
                list.Add(new Stroke(.24f, false, .3f, .02f, .31f, .5f, .3f, 1f));
                list.Add(new Stroke(.2f, false, .34f, .38f, .55f, .5f, .74f, .66f));
                list.AddRange(Dakuten());
                break;
            case 'ン':
                list.Add(new Stroke(.2f, false, .1f, .14f, .38f, .36f));
                list.Add(new Stroke(.26f, false, .08f, .96f, .45f, .82f, .75f, .52f, .96f, .1f));
                break;
            case 'カ':
                list.Add(new Stroke(.2f, false, .1f, .3f, .5f, .27f, .86f, .25f, .82f, .6f, .7f, .98f));
                list.Add(new Stroke(.22f, false, .5f, .02f, .44f, .45f, .28f, .78f, .06f, 1f));
                break;
            case 'ガ':
                list.AddRange(Glyph('カ'));
                list.AddRange(Dakuten());
                break;
            case 'ッ':
                list.Add(new Stroke(.17f, false, .14f, .42f, .27f, .66f));
                list.Add(new Stroke(.17f, false, .4f, .38f, .52f, .62f));
                list.Add(new Stroke(.21f, false, .82f, .36f, .72f, .7f, .36f, 1f));
                break;
            case 'バ':
                list.Add(new Stroke(.24f, false, .4f, .24f, .28f, .62f, .06f, .96f));
                list.Add(new Stroke(.24f, false, .56f, .26f, .76f, .58f, .96f, .9f));
                list.AddRange(Dakuten());
                break;
            case 'キ':
                list.Add(new Stroke(.18f, false, .12f, .32f, .5f, .28f, .88f, .22f));
                list.Add(new Stroke(.2f, false, .04f, .6f, .5f, .54f, .96f, .48f));
                list.Add(new Stroke(.24f, false, .42f, .02f, .5f, .5f, .6f, 1f));
                break;
            case 'グ':
                list.Add(new Stroke(.2f, false, .42f, .04f, .26f, .3f, .06f, .52f));
                list.Add(new Stroke(.22f, false, .32f, .22f, .62f, .2f, .88f, .2f, .74f, .62f, .26f, 1f));
                list.AddRange(Dakuten());
                break;
        }
        return list.ToArray();
    }

    class Palette { public Color Top, Bottom, Ink, Streak; }

    static void Words()
    {
        var purple = new Palette { Top = Color.FromArgb(206, 120, 255), Bottom = Color.FromArgb(88, 28, 214), Ink = Color.FromArgb(14, 6, 24), Streak = Color.FromArgb(70, 40, 200) };
        var red = new Palette { Top = Color.FromArgb(255, 150, 96), Bottom = Color.FromArgb(206, 18, 44), Ink = Color.FromArgb(20, 6, 10), Streak = Color.FromArgb(150, 10, 30) };
        // strike words follow the judgement colours: BAD gray-blue, GOOD yellow, PERFECT hot pink
        var bad = new Palette { Top = Color.FromArgb(214, 224, 238), Bottom = Color.FromArgb(104, 118, 146), Ink = Color.FromArgb(10, 12, 20), Streak = Color.FromArgb(84, 98, 126) };
        var good = new Palette { Top = Color.FromArgb(255, 244, 130), Bottom = Color.FromArgb(255, 158, 0), Ink = Color.FromArgb(26, 12, 4), Streak = Color.FromArgb(232, 128, 0) };
        var perfect = new Palette { Top = Color.FromArgb(255, 150, 206), Bottom = Color.FromArgb(232, 18, 124), Ink = Color.FromArgb(24, 4, 14), Streak = Color.FromArgb(200, 10, 110) };
        Word("word_don", "ドン", bad, new[] { 1.15f, 1f }, 1);
        Word("word_doka", "ドカッ", good, new[] { 1.1f, .95f, .62f }, 2);
        Word("word_baki", "バキッ", perfect, new[] { 1.15f, .95f, .62f }, 3);
        Word("word_ga", "ガッ", red, new[] { 1.15f, .7f }, 4);
        Word("word_gu", "グッ", red, new[] { 1.15f, .7f }, 5);
    }

    static void Word(string name, string text, Palette pal, float[] scales, int seed)
    {
        const int W = 1024, H = 512;
        var rng = new Random(seed * 101);
        // Lay glyphs out left to right with a forward lean and a little baseline wave.
        var polys = new List<PointF[]>();
        var streaks = new List<PointF[]>();
        var splinters = new List<PointF[]>();
        float total = 0;
        foreach (float s in scales) total += s * .86f;
        // letters sit right of centre; the motion tail sweeps in from the left edge underneath them
        float unit = Math.Min((W * .7f) / total, H * .62f);
        float x0 = (W - total * unit) * .5f + W * .08f;
        const float lean = .32f;
        for (int gi = 0; gi < text.Length; gi++)
        {
            float gs = unit * scales[gi];
            bool small = scales[gi] < .75f;
            float baseY = H * .5f + unit * .36f - (small ? 0 : 0) + (float)Math.Sin(gi * 1.7f) * unit * .04f;
            float topY = baseY - gs * .92f;
            foreach (var st in Glyph(text[gi]))
            {
                var pts = new PointF[st.P.Length];
                for (int i = 0; i < pts.Length; i++)
                {
                    float gx = st.P[i].X * gs, gy = st.P[i].Y * gs * .92f;
                    float jx = (float)(rng.NextDouble() - .5) * gs * .03f, jy = (float)(rng.NextDouble() - .5) * gs * .03f;
                    float y = topY + gy + jy;
                    pts[i] = new PointF(x0 + gx + jx + (baseY - y) * lean, y);
                }
                var centre = Spline(pts, 14);
                float bw = st.W * gs * 1.45f;
                polys.Add(Brush(centre, t => bw * Nail(t), rng, bw * .06f));
                // speed streaks trailing from the stroke's blunt start
                PointF a = centre[0], b = centre[Math.Min(4, centre.Length - 1)];
                float dx = a.X - b.X, dy = a.Y - b.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len > 1e-3f && rng.NextDouble() < .7)
                {
                    dx /= len; dy /= len;
                    for (int k = 0; k < 2; k++)
                    {
                        float off = (float)(rng.NextDouble() - .5) * bw * .8f;
                        float sl = gs * (float)(.25 + rng.NextDouble() * .35);
                        var line = new[] { new PointF(a.X - dy * off, a.Y + dx * off), new PointF(a.X - dy * off + dx * sl, a.Y + dx * off + dy * sl) };
                        float sw = bw * (float)(.12 + rng.NextDouble() * .12);
                        streaks.Add(Brush(Spline(line, 6), t => sw * (1 - t), rng, 0));
                    }
                }
            }
            x0 += gs * .86f;
        }
        // motion tail: one long brush stroke under the letters - hair-thin at the left edge, swelling under the word,
        // then flicking up past the last letter to a point. It shares the letters' fill and outline.
        var tail = Spline(new[]
        {
            new PointF(W * .01f, H * (.9f + (float)rng.NextDouble() * .03f)), new PointF(W * .22f, H * .86f),
            new PointF(W * .5f, H * .82f), new PointF(W * .78f, H * .72f), new PointF(W * .9f, H * .52f),
            new PointF(W * .97f, H * (.26f + (float)rng.NextDouble() * .06f))
        }, 20);
        float tailW = H * .11f;
        polys.Add(Brush(tail, t => tailW * (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(t, .8)), .9) * (.25f + .75f * Clamp01(t * 2.2f)), rng, tailW * .05f));
        // dry-brush hairs fraying off the tail's thin end, pointing back where the word came from
        for (int k = 0; k < 9; k++)
        {
            int at = 2 + rng.Next(tail.Length / 3);
            PointF a = tail[at], b = tail[Math.Min(at + 3, tail.Length - 1)];
            float dx = a.X - b.X, dy = a.Y - b.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-3f) continue;
            dx /= len; dy /= len;
            float off = (float)(rng.NextDouble() - .5) * tailW * 1.6f;
            float sl = W * (float)(.08 + rng.NextDouble() * .16);
            var start = new PointF(a.X - dy * off, a.Y + dx * off);
            var line = new[] { start, new PointF(start.X + dx * sl, start.Y + dy * sl - H * .01f) };
            float sw = tailW * (float)(.1 + rng.NextDouble() * .16);
            streaks.Add(Brush(Spline(line, 6), t => sw * (1 - t), rng, 0));
        }

        // black splinters bursting around the word
        for (int k = 0; k < 9; k++)
        {
            double ang = rng.NextDouble() * Math.PI * 2;
            float r0 = H * (float)(.3 + rng.NextDouble() * .08), r1 = r0 + H * (float)(.08 + rng.NextDouble() * .14);
            float ex = 1.7f;
            var line = new[] { new PointF(W * .5f + (float)Math.Cos(ang) * r0 * ex, H * .5f + (float)Math.Sin(ang) * r0),
                new PointF(W * .5f + (float)Math.Cos(ang) * r1 * ex, H * .5f + (float)Math.Sin(ang) * r1) };
            float sw = H * (float)(.025 + rng.NextDouble() * .03);
            splinters.Add(Brush(Spline(line, 6), t => sw * Nail(t), rng, 0));
        }

        float outline = unit * .07f;
        var inkMask = Mask(W, H, g =>
        {
            using (var b = new SolidBrush(Color.Black))
            using (var pen = new Pen(Color.Black, outline * 2) { LineJoin = LineJoin.Miter, MiterLimit = 3 })
            {
                foreach (var p in polys) { g.FillPolygon(b, p); g.DrawPolygon(pen, p); }
                foreach (var p in splinters) g.FillPolygon(b, p);
            }
        });
        var fillMask = Mask(W, H, g => { using (var b = new SolidBrush(Color.Black)) foreach (var p in polys) g.FillPolygon(b, p); });
        var streakMask = Mask(W, H, g => { using (var b = new SolidBrush(Color.Black)) foreach (var p in streaks) g.FillPolygon(b, p); });

        var img = new Img(W, H);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float ink = inkMask[i], fill = fillMask[i], streak = streakMask[i];
                if (ink <= 0 && streak <= 0) continue;
                float gy = Clamp01((y - H * .2f) / (H * .6f)) * .8f + Clamp01((W - x) / (float)W) * .2f;
                Color body = Mix(pal.Top, pal.Bottom, gy);
                // halftone dots darken the lower half a touch
                float cell = 9f, hx = (x % cell) - cell * .5f, hy = (y % cell) - cell * .5f;
                if (hx * hx + hy * hy < cell * cell * .09f * gy) body = Mix(body, pal.Bottom, .45f);
                Color col = Mix(pal.Ink, body, fill);
                float a = Math.Max(ink, fill);
                if (streak > 0 && ink < 1) { col = Mix(pal.Streak, col, ink); a = Math.Max(a, streak * .9f); }
                float erosion = .2f + .7f * Clamp01((float)x / W) + (Fbm(x * .02f, y * .02f, seed) - .5f) * .2f;
                img.Set(x, y, col, a * Clamp01(erosion));
            }
        img.Bleed();
        img.Save(name);
    }
}
