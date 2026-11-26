using UnityEngine;

namespace NeonDrift.Rendering
{
    /// <summary>Procedural textures: glow sprites, tileable noise, building facades and neon sign shapes.</summary>
    public static class TexGen
    {
        static Texture2D _glowDot, _noise, _facade, _facadeEmission, _signAtlas, _spotDisk, _ring, _line;

        public const int FacadeCells = 8;

        public static Texture2D GlowDot { get { return _glowDot ?? (_glowDot = BuildGlowDot(64)); } }
        public static Texture2D Noise { get { return _noise ?? (_noise = BuildNoise(128)); } }
        public static Texture2D Facade { get { if (_facade == null) BuildFacade(256); return _facade; } }
        public static Texture2D FacadeEmission { get { if (_facadeEmission == null) BuildFacade(256); return _facadeEmission; } }
        public static Texture2D SignAtlas { get { return _signAtlas ?? (_signAtlas = BuildSignAtlas(256)); } }
        public static Texture2D SpotDisk { get { return _spotDisk ?? (_spotDisk = BuildDisk(128, 0.75f)); } }
        public static Texture2D Ring { get { return _ring ?? (_ring = BuildRing(128)); } }
        /// <summary>Soft line profile across V (trail renderers stretch it along U).</summary>
        public static Texture2D Line { get { return _line ?? (_line = BuildLine(64)); } }

        static Texture2D New(int w, int h, TextureWrapMode wrap)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.wrapMode = wrap;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        static Texture2D BuildGlowDot(int size)
        {
            Texture2D t = New(size, size, TextureWrapMode.Clamp);
            Color[] px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (0.6f + 0.4f * a) + Mathf.Clamp01(1f - d * 3f) * 0.6f;
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D BuildDisk(int size, float hardness)
        {
            Texture2D t = New(size, size, TextureWrapMode.Clamp);
            Color[] px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float a = 1f - Mathf.SmoothStep(hardness, 1f, d);
                    a *= 0.75f + 0.25f * (1f - d);
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D BuildLine(int size)
        {
            Texture2D t = New(8, size, TextureWrapMode.Clamp);
            Color[] px = new Color[8 * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y / (float)(size - 1)) * 2f - 1f;
                float a = Mathf.Exp(-v * v * 9f) * 0.6f + Mathf.Exp(-v * v * 60f) * 0.6f;
                for (int x = 0; x < 8; x++) px[y * 8 + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D BuildRing(int size)
        {
            Texture2D t = New(size, size, TextureWrapMode.Clamp);
            Color[] px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float k = (d - 0.82f) / 0.1f;
                    float a = Mathf.Exp(-k * k) + Mathf.Clamp01(1f - d) * 0.15f;
                    px[y * size + x] = new Color(1f, 1f, 1f, d > 1f ? 0f : Mathf.Clamp01(a));
                }
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>Tileable value noise with a few octaves (seamless because the lattice wraps).</summary>
        static Texture2D BuildNoise(int size)
        {
            Texture2D t = New(size, size, TextureWrapMode.Repeat);
            System.Random rng = new System.Random(1337);
            Color[] px = new Color[size * size];
            float[] acc = new float[size * size];
            float amp = 1f, total = 0f;
            for (int cells = 4; cells <= 32; cells *= 2)
            {
                float[] lattice = new float[cells * cells];
                for (int i = 0; i < lattice.Length; i++) lattice[i] = (float)rng.NextDouble();
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float fx = x * cells / (float)size, fy = y * cells / (float)size;
                        int x0 = (int)fx, y0 = (int)fy;
                        float tx = fx - x0, ty = fy - y0;
                        tx = tx * tx * (3f - 2f * tx);
                        ty = ty * ty * (3f - 2f * ty);
                        int x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                        float a = Mathf.Lerp(lattice[y0 * cells + x0], lattice[y0 * cells + x1], tx);
                        float b = Mathf.Lerp(lattice[y1 * cells + x0], lattice[y1 * cells + x1], tx);
                        acc[y * size + x] += Mathf.Lerp(a, b, ty) * amp;
                    }
                total += amp;
                amp *= 0.5f;
            }
            for (int i = 0; i < px.Length; i++)
            {
                float v = acc[i] / total;
                px[i] = new Color(v, v, v, 1f);
            }
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>8x8 window grid; albedo is dark glass/wall, emission holds the randomly lit windows.</summary>
        static void BuildFacade(int size)
        {
            _facade = New(size, size, TextureWrapMode.Repeat);
            _facadeEmission = New(size, size, TextureWrapMode.Repeat);
            System.Random rng = new System.Random(42);
            Color[] alb = new Color[size * size];
            Color[] emi = new Color[size * size];
            int cell = size / FacadeCells;
            Color wall = new Color(0.16f, 0.14f, 0.22f);
            Color glass = new Color(0.07f, 0.08f, 0.13f);
            Color[] warm = { new Color(1f, 0.78f, 0.45f), new Color(1f, 0.55f, 0.85f), new Color(0.45f, 0.85f, 1f), new Color(0.75f, 0.6f, 1f) };
            for (int cy = 0; cy < FacadeCells; cy++)
                for (int cx = 0; cx < FacadeCells; cx++)
                {
                    bool lit = rng.NextDouble() < 0.42;
                    Color glow = warm[rng.Next(warm.Length)] * (0.55f + 0.45f * (float)rng.NextDouble());
                    for (int y = 0; y < cell; y++)
                        for (int x = 0; x < cell; x++)
                        {
                            int i = (cy * cell + y) * size + cx * cell + x;
                            bool window = x >= 6 && x < cell - 6 && y >= 5 && y < cell - 7;
                            float shade = 0.9f + 0.1f * (y / (float)cell);
                            alb[i] = window ? glass : wall * shade;
                            emi[i] = window && lit ? glow * (0.8f + 0.2f * (y / (float)cell)) : Color.black;
                            emi[i].a = 1f;
                            alb[i].a = 1f;
                        }
                }
            _facade.SetPixels(alb);
            _facade.Apply(true, true);
            _facadeEmission.SetPixels(emi);
            _facadeEmission.Apply(true, true);
        }

        /// <summary>UV of a pixel that is plain wall, used for roofs so they never show windows.</summary>
        public static Vector2 FacadeWallUV { get { return new Vector2(2f / 256f, 2f / 256f); } }

        /// <summary>2x2 atlas of neon tube shapes (white, tinted by vertex colour).</summary>
        static Texture2D BuildSignAtlas(int size)
        {
            Texture2D t = New(size, size, TextureWrapMode.Clamp);
            Color[] px = new Color[size * size];
            int half = size / 2;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int cell = (y >= half ? 2 : 0) + (x >= half ? 1 : 0);
                    float u = (x % half) / (float)half * 2f - 1f;
                    float v = (y % half) / (float)half * 2f - 1f;
                    float d = SignDistance(cell, u, v);
                    float core = Mathf.Exp(-(d * d) / 0.0012f);
                    float halo = Mathf.Exp(-(d * d) / 0.02f) * 0.45f;
                    float edgeFade = Mathf.Clamp01((1f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * 8f);
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(core + halo) * edgeFade);
                }
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        static float SignDistance(int shape, float u, float v)
        {
            switch (shape)
            {
                case 0: // frame with two "text" bars
                {
                    float frame = Mathf.Abs(RoundedBox(u, v, 0.78f, 0.5f, 0.15f));
                    float bar1 = Segment(u, v, -0.5f, 0.12f, 0.5f, 0.12f);
                    float bar2 = Segment(u, v, -0.5f, -0.15f, 0.25f, -0.15f);
                    return Mathf.Min(frame, Mathf.Min(bar1, bar2));
                }
                case 1: // ring with dot
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    return Mathf.Min(Mathf.Abs(r - 0.68f), Mathf.Abs(r - 0.12f));
                }
                case 2: // triangle outline
                {
                    float a = Segment(u, v, -0.7f, -0.5f, 0.7f, -0.5f);
                    float b = Segment(u, v, 0.7f, -0.5f, 0f, 0.7f);
                    float c = Segment(u, v, 0f, 0.7f, -0.7f, -0.5f);
                    return Mathf.Min(a, Mathf.Min(b, c));
                }
                default: // chevrons >>
                {
                    float d = 10f;
                    for (int i = 0; i < 3; i++)
                    {
                        float ox = -0.55f + i * 0.45f;
                        d = Mathf.Min(d, Segment(u, v, ox, 0.45f, ox + 0.3f, 0f));
                        d = Mathf.Min(d, Segment(u, v, ox + 0.3f, 0f, ox, -0.45f));
                    }
                    return d;
                }
            }
        }

        static float RoundedBox(float x, float y, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(x) - hw + r, qy = Mathf.Abs(y) - hh + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax, pay = py - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
