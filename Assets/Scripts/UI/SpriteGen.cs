using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonDrift.UI
{
    /// <summary>Procedural UI sprites drawn from signed distance functions (white, tinted by Image.color).</summary>
    public static class SpriteGen
    {
        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        public static Sprite RoundedRect { get { return Get("rrect", () => Sliced(64, 22, (x, y) => RoundBox(x, y, 1f, 1f, 0.66f))); } }
        public static Sprite RoundedOutline { get { return Get("routline", () => Sliced(64, 22, (x, y) => Mathf.Abs(RoundBox(x, y, 0.94f, 0.94f, 0.6f)) - 0.05f)); } }
        public static Sprite SoftGlow { get { return Get("softglow", BuildSoftGlow); } }
        public static Sprite Circle { get { return Get("circle", () => Simple(64, (x, y) => Mathf.Sqrt(x * x + y * y) - 0.94f)); } }
        public static Sprite GlowDot { get { return Get("glowdot", BuildGlowDot); } }
        public static Sprite Star { get { return Get("star", () => Simple(128, (x, y) => Polygon(x, y, StarPoints()))); } }
        public static Sprite Vignette { get { return Get("vignette", BuildVignette); } }
        public static Sprite Scanlines { get { return Get("scan", BuildScanlines); } }
        public static Sprite White { get { return Get("white", () => Simple(8, (x, y) => -1f)); } }

        public static Sprite Play { get { return Icon("play", (x, y) => Polygon(x, y, new[] { new Vector2(-0.38f, -0.55f), new Vector2(-0.38f, 0.55f), new Vector2(0.58f, 0f) })); } }
        public static Sprite Pause { get { return Icon("pause", (x, y) => Mathf.Min(Box(x + 0.25f, y, 0.13f, 0.5f), Box(x - 0.25f, y, 0.13f, 0.5f))); } }
        public static Sprite Restart { get { return Icon("restart", RestartSdf); } }
        public static Sprite Home { get { return Icon("home", HomeSdf); } }
        public static Sprite Lock { get { return Icon("lock", LockSdf); } }
        public static Sprite Gear { get { return Icon("gear", GearSdf); } }
        public static Sprite Grid { get { return Icon("grid", GridSdf); } }
        public static Sprite Arrow { get { return Icon("arrow", (x, y) => Polygon(x, y, new[] { new Vector2(0f, 0.65f), new Vector2(0.5f, -0.45f), new Vector2(0f, -0.2f), new Vector2(-0.5f, -0.45f) })); } }
        public static Sprite Siren { get { return Icon("siren", SirenSdf); } }
        public static Sprite Bolt { get { return Icon("bolt", (x, y) => Polygon(x, y, new[] { new Vector2(0.12f, 0.7f), new Vector2(-0.4f, -0.05f), new Vector2(-0.02f, -0.05f), new Vector2(-0.14f, -0.7f), new Vector2(0.42f, 0.1f), new Vector2(0.04f, 0.1f) })); } }
        public static Sprite Heart { get { return Icon("heart", HeartSdf); } }
        public static Sprite ChevronLeft { get { return Icon("chevl", (x, y) => Mathf.Min(Segment(x, y, 0.2f, 0.45f, -0.2f, 0f), Segment(x, y, -0.2f, 0f, 0.2f, -0.45f)) - 0.11f); } }
        public static Sprite ChevronRight { get { return Icon("chevr", (x, y) => Mathf.Min(Segment(x, y, -0.2f, 0.45f, 0.2f, 0f), Segment(x, y, 0.2f, 0f, -0.2f, -0.45f)) - 0.11f); } }
        public static Sprite Check { get { return Icon("check", (x, y) => Mathf.Min(Segment(x, y, -0.45f, 0f, -0.12f, -0.35f), Segment(x, y, -0.12f, -0.35f, 0.5f, 0.38f)) - 0.11f); } }
        public static Sprite Exit { get { return Icon("exit", (x, y) => Mathf.Min(Segment(x, y, -0.4f, -0.4f, 0.4f, 0.4f), Segment(x, y, -0.4f, 0.4f, 0.4f, -0.4f)) - 0.11f); } }

        static Sprite Get(string key, Func<Sprite> build)
        {
            Sprite s;
            if (!_cache.TryGetValue(key, out s))
            {
                s = build();
                _cache[key] = s;
            }
            return s;
        }

        static Sprite Icon(string key, Func<float, float, float> sdf)
        {
            return Get("icon_" + key, () => Simple(128, sdf));
        }

        static Texture2D Rasterize(int size, Func<float, float, float> sdf)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];
            float pixel = 2f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(0.5f - sdf(u, v) / pixel);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }

        static Sprite Simple(int size, Func<float, float, float> sdf)
        {
            Texture2D t = Rasterize(size, sdf);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
        }

        static Sprite Sliced(int size, int border, Func<float, float, float> sdf)
        {
            Texture2D t = Rasterize(size, sdf);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        static Sprite BuildSoftGlow()
        {
            const int size = 96;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float d = RoundBox(u, v, 0.55f, 0.55f, 0.2f);
                    float a = Mathf.Clamp01(1f - Mathf.Max(0f, d) / 0.45f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            t.SetPixels(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(46, 46, 46, 46));
        }

        static Sprite BuildGlowDot()
        {
            const int size = 64;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                    px[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            t.SetPixels(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
        }

        static Sprite BuildVignette()
        {
            const int size = 256;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(u * u * 0.8f + v * v);
                    float a = Mathf.SmoothStep(0.55f, 1.35f, d);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
        }

        static Sprite BuildScanlines()
        {
            Texture2D t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Point;
            Color[] px = new Color[16];
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color(1f, 1f, 1f, y == 0 ? 1f : 0f);
            t.SetPixels(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
        }

        // ---------------- SDF helpers (coordinates in -1..1, negative inside) ----------------

        static float Box(float x, float y, float hw, float hh)
        {
            float dx = Mathf.Abs(x) - hw, dy = Mathf.Abs(y) - hh;
            float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        static float RoundBox(float x, float y, float hw, float hh, float r)
        {
            return Box(x, y, hw - r, hh - r) - r;
        }

        static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax, pay = py - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static float Polygon(float x, float y, Vector2[] pts)
        {
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                Vector2 a = pts[j], b = pts[i];
                d = Mathf.Min(d, Segment(x, y, a.x, a.y, b.x, b.y));
                if (((b.y > y) != (a.y > y)) && (x < (a.x - b.x) * (y - b.y) / (a.y - b.y) + b.x)) inside = !inside;
            }
            return inside ? -d : d;
        }

        static Vector2[] StarPoints()
        {
            Vector2[] p = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 0.95f : 0.42f;
                p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.05f);
            }
            return p;
        }

        static float RestartSdf(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ring = Mathf.Abs(r - 0.45f) - 0.11f;
            float angle = Mathf.Atan2(y, x);
            if (angle > 0.2f && angle < 1.2f) ring = Mathf.Max(ring, 0.05f);
            float head = Polygon(x, y, new[] { new Vector2(0.2f, 0.62f), new Vector2(0.72f, 0.48f), new Vector2(0.42f, 0.05f) });
            return Mathf.Min(ring, head);
        }

        static float HomeSdf(float x, float y)
        {
            float roof = Polygon(x, y, new[] { new Vector2(-0.68f, 0.02f), new Vector2(0f, 0.66f), new Vector2(0.68f, 0.02f) });
            float body = Box(x, y + 0.3f, 0.45f, 0.34f);
            float door = Box(x, y + 0.42f, 0.12f, 0.22f);
            return Mathf.Max(Mathf.Min(roof, body), -door);
        }

        static float LockSdf(float x, float y)
        {
            float body = RoundBox(x, y + 0.22f, 0.5f, 0.38f, 0.1f);
            float r = Mathf.Sqrt(x * x + (y - 0.18f) * (y - 0.18f));
            float shackle = Mathf.Max(Mathf.Abs(r - 0.3f) - 0.09f, 0.18f - y);
            float hole = Box(x, y + 0.24f, 0.06f, 0.12f);
            return Mathf.Max(Mathf.Min(body, shackle), -hole);
        }

        static float GearSdf(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y, x);
            float teeth = Mathf.Clamp01(Mathf.Cos(a * 8f) * 2.5f + 0.5f);
            float outer = r - (0.5f + 0.16f * teeth);
            return Mathf.Max(outer, -(r - 0.2f));
        }

        static float GridSdf(float x, float y)
        {
            float d = float.MaxValue;
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    d = Mathf.Min(d, RoundBox(x - i * 0.45f, y - j * 0.45f, 0.17f, 0.17f, 0.05f));
            return d;
        }

        static float SirenSdf(float x, float y)
        {
            float dome = Mathf.Max(Mathf.Sqrt(x * x + (y + 0.15f) * (y + 0.15f)) - 0.45f, -(y + 0.15f));
            float baseBar = RoundBox(x, y + 0.3f, 0.62f, 0.13f, 0.05f);
            float ray1 = Segment(x, y, 0f, 0.48f, 0f, 0.68f) - 0.06f;
            float ray2 = Segment(x, y, 0.5f, 0.3f, 0.66f, 0.44f) - 0.06f;
            float ray3 = Segment(x, y, -0.5f, 0.3f, -0.66f, 0.44f) - 0.06f;
            return Mathf.Min(Mathf.Min(dome, baseBar), Mathf.Min(ray1, Mathf.Min(ray2, ray3)));
        }

        static float HeartSdf(float x, float y)
        {
            y += 0.1f;
            float l = Mathf.Sqrt((x + 0.25f) * (x + 0.25f) + (y - 0.2f) * (y - 0.2f)) - 0.3f;
            float r = Mathf.Sqrt((x - 0.25f) * (x - 0.25f) + (y - 0.2f) * (y - 0.2f)) - 0.3f;
            float tri = Polygon(x, y, new[] { new Vector2(-0.53f, 0.1f), new Vector2(0f, -0.6f), new Vector2(0.53f, 0.1f) });
            return Mathf.Min(Mathf.Min(l, r), tri);
        }
    }
}
