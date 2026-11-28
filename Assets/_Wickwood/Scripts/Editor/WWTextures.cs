// Wickwood editor toolkit - procedural tileable stylized textures.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWTextures
    {
        const int S = 512;

        // Tileable fractal noise in 0..1
        static float TNoise(float x, float y, float period, float seed)
        {
            float N(float a, float b) => Mathf.PerlinNoise(a + seed, b + seed * 0.37f);
            float fx = x / S, fy = y / S;
            float px = x / S * period, py = y / S * period;
            float n00 = N(px, py), n10 = N(px - period, py), n01 = N(px, py - period), n11 = N(px - period, py - period);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, fx), Mathf.Lerp(n01, n11, fx), fy);
        }
        static float FBM(float x, float y, float period, float seed, int oct = 4)
        {
            float sum = 0, amp = 0.5f, tot = 0;
            for (int o = 0; o < oct; o++) { sum += TNoise(x, y, period, seed + o * 17.3f) * amp; tot += amp; amp *= 0.5f; period *= 2; }
            return sum / tot;
        }
        static float Hash(int x, int y, int s) { unchecked { int h = x * 374761393 + y * 668265263 + s * 982451653; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF; } }

        // Worley / voronoi cells, tileable on a grid of 'cells'
        static void Voronoi(float x, float y, int cells, int seed, out float d1, out float d2, out int id)
        {
            float cx = x / S * cells, cy = y / S * cells;
            int ix = Mathf.FloorToInt(cx), iy = Mathf.FloorToInt(cy);
            d1 = 9; d2 = 9; id = 0;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int gx = ix + ox, gy = iy + oy;
                    int wx = ((gx % cells) + cells) % cells, wy = ((gy % cells) + cells) % cells;
                    float px = gx + 0.15f + 0.7f * Hash(wx, wy, seed), py = gy + 0.15f + 0.7f * Hash(wy, wx, seed + 3);
                    float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                    if (d < d1) { d2 = d1; d1 = d; id = wx * 131 + wy; } else if (d < d2) d2 = d;
                }
        }

        static Texture2D Save(Color[] px, string name, bool linear = false)
        {
            WWPaths.Ensure(WWPaths.Tex);
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true, linear);
            tex.SetPixels(px); tex.Apply();
            string path = WWPaths.Tex + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = true;
            imp.sRGBTexture = !linear;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color[] Gen(System.Func<int, int, Color> f)
        {
            var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) px[y * S + x] = f(x, y);
            return px;
        }

        static Texture2D SaveSmall(Color[] px, int size, string name)
        {
            WWPaths.Ensure(WWPaths.Tex);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.SetPixels(px); tex.Apply();
            string path = WWPaths.Tex + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Clamp; imp.alphaIsTransparency = true; imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// Soft round glow dot (white with alpha falloff) for particles.
        public static Texture2D SoftDot(string name)
        {
            const int n = 64; var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x - n / 2 + 0.5f, y - n / 2 + 0.5f).magnitude / (n / 2);
                float a = Mathf.Clamp01(1 - d); a = a * a * (3 - 2 * a);
                px[y * n + x] = new Color(1, 1, 1, a);
            }
            return SaveSmall(px, n, name);
        }

        /// Four-point twinkle star for magic sparkles.
        public static Texture2D Sparkle(string name)
        {
            const int n = 64; var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x - n / 2 + 0.5f) / (n / 2), dy = Mathf.Abs(y - n / 2 + 0.5f) / (n / 2);
                float star = Mathf.Clamp01(1 - (dx * dy * 18 + Mathf.Max(dx, dy)));
                float core = Mathf.Clamp01(1 - new Vector2(dx, dy).magnitude * 2.2f);
                float a = Mathf.Clamp01(star * 1.3f + core * core);
                px[y * n + x] = new Color(1, 1, 1, a);
            }
            return SaveSmall(px, n, name);
        }

        /// Rounded rectangle UI sprite (white), to be 9-sliced.
        public static Sprite RoundedSprite(string name, int size = 64, int radius = 24, int border = 0, float borderAlpha = 1f)
        {
            var px = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude;
                float a = Mathf.Clamp01(radius - d + 0.5f);
                Color c = new Color(1, 1, 1, a);
                if (border > 0 && d > radius - border) c = new Color(0.86f, 0.8f, 0.74f, a * borderAlpha);
                px[y * size + x] = c;
            }
            var tex = SaveSmall(px, size, name);
            string path = AssetDatabase.GetAssetPath(tex);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.mipmapEnabled = false;
            imp.spriteBorder = new Vector4(radius, radius, radius, radius);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---- wool fibre layer shared by the felt textures: short tangled strands + fine grain (tileable)
        static float Fibres(int x, int y, float seed)
        {
            float best = 0;
            for (int k = 0; k < 3; k++)
            {
                float ang = k * 2.1f + seed;
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                float u = (x * ca - y * sa), v = (x * sa + y * ca);
                // stretched noise -> ridges = fibres (wrapped so it tiles)
                float n = TNoise(Mathf.Repeat(u * 0.9f, S), Mathf.Repeat(v * 3.5f, S), 48, seed + k * 13);
                float ridge = 1f - Mathf.Abs(n * 2f - 1f);
                best = Mathf.Max(best, Mathf.Pow(ridge, 6f));
            }
            return best * 0.6f + TNoise(x, y, 96, seed + 40) * 0.4f;
        }

        /// Patchwork of soft felt pieces in several greens (like a hand-felted moss mat).
        public static Texture2D FeltMoss(string name, Color[] patches, int cells, float seed)
        {
            return Save(Gen((x, y) =>
            {
                Voronoi(x, y, cells, (int)seed, out float d1, out float d2, out int id);
                Color c = patches[(int)(Hash(id, 3, (int)seed) * patches.Length) % patches.Length];
                // soften patch borders by blending toward a second colour near edges
                Color c2 = patches[(int)(Hash(id, 7, (int)seed) * patches.Length) % patches.Length];
                float edge = Mathf.SmoothStep(0f, 0.18f, d2 - d1);
                c = Color.Lerp(Color.Lerp(c, c2, 0.5f), c, edge);
                float f = Fibres(x, y, seed);
                c *= 0.86f + f * 0.26f;
                c *= 0.95f + FBM(x, y, 6, seed + 3, 3) * 0.1f;
                // a few tiny felt specks (flowers / seeds) - very sparse
                if (Hash(x / 6, y / 6, (int)seed + 9) > 0.9975f) c = Color.Lerp(c, new Color(0.97f, 0.88f, 0.55f), 0.7f);
                c.a = 1; return c;
            }), name);
        }

        /// Warm felted earth for paths: soft beige-brown wool with darker matted strands.
        public static Texture2D FeltPath(string name, Color a, Color b, float seed)
        {
            return Save(Gen((x, y) =>
            {
                float n = FBM(x, y, 5, seed);
                Color c = Color.Lerp(a, b, Mathf.SmoothStep(0.3f, 0.7f, n));
                float f = Fibres(x, y, seed + 5);
                c *= 0.84f + f * 0.3f;
                Voronoi(x, y, 22, (int)seed, out float d1, out _, out int id);
                if (Hash(id, 5, (int)seed) < 0.2f && d1 < 0.2f) c = Color.Lerp(c, c * 1.12f, Mathf.SmoothStep(0.2f, 0.08f, d1)); // little felt pebbles
                c.a = 1; return c;
            }), name);
        }

        public static Texture2D Grass(string name, Color a, Color b, float seed)
        {
            return Save(Gen((x, y) =>
            {
                float n = FBM(x, y, 4, seed);
                float d = FBM(x, y, 24, seed + 50, 2);
                Color c = Color.Lerp(a, b, Mathf.SmoothStep(0.3f, 0.7f, n));
                c *= 0.92f + d * 0.16f;
                if (Hash(x / 3, y / 3, (int)seed) > 0.985f) c *= 1.12f; // tiny light flecks
                c.a = 1; return c;
            }), name);
        }

        public static Texture2D Dirt(string name, Color a, Color b, float seed, float pebbles)
        {
            return Save(Gen((x, y) =>
            {
                float n = FBM(x, y, 6, seed);
                Color c = Color.Lerp(a, b, n);
                Voronoi(x, y, 28, (int)seed, out float d1, out _, out int id);
                if (Hash(id, 7, (int)seed) < pebbles && d1 < 0.22f)
                    c = Color.Lerp(c, c * (1.15f + Hash(id, 3, 1) * 0.1f), Mathf.SmoothStep(0.22f, 0.12f, d1));
                c *= 0.94f + FBM(x, y, 32, seed + 9, 2) * 0.12f;
                c.a = 1; return c;
            }), name);
        }

        public static Texture2D Cobble(string name, Color stone, Color grout, int cells, float seed)
        {
            return Save(Gen((x, y) =>
            {
                Voronoi(x, y, cells, (int)seed, out float d1, out float d2, out int id);
                float edge = d2 - d1;
                float tone = 0.85f + Hash(id, 1, (int)seed) * 0.25f;
                Color c = stone * tone * (0.92f + FBM(x, y, 16, seed, 2) * 0.16f);
                c = Color.Lerp(grout, c, Mathf.SmoothStep(0.04f, 0.12f, edge));
                c *= Mathf.Lerp(1.06f, 0.94f, Mathf.Clamp01(d1 * 1.4f)); // soft rounded look
                c.a = 1; return c;
            }), name);
        }

        /// Light, near-white plank texture to be tinted by the material colour.
        public static Texture2D Planks(string name, int planks, float seed)
        {
            return Save(Gen((x, y) =>
            {
                float u = x / (float)S * planks;
                int pi = Mathf.FloorToInt(u);
                float fu = u - pi;
                float tone = 0.86f + Hash(pi % planks, 0, (int)seed) * 0.14f;
                float grain = Mathf.PerlinNoise(x * 0.09f + pi * 13, y * 0.006f + seed) * 0.5f + Mathf.PerlinNoise(x * 0.3f + pi * 7, y * 0.02f) * 0.5f;
                float v = tone * (0.9f + grain * 0.12f);
                float gap = Mathf.SmoothStep(0.0f, 0.05f, fu) * Mathf.SmoothStep(1.0f, 0.95f, fu);
                v *= Mathf.Lerp(0.55f, 1f, gap);
                // knots
                float kx = (pi + 0.5f) / planks * S, ky = Hash(pi % planks, 5, (int)seed) * S;
                float kd = new Vector2(x - kx, Mathf.Repeat(y - ky + S / 2, S) - S / 2).magnitude;
                if (Hash(pi % planks, 9, (int)seed) > 0.5f) v *= Mathf.Lerp(0.8f, 1f, Mathf.SmoothStep(4, 10, kd));
                return new Color(v, v * 0.98f, v * 0.96f, 1);
            }), name);
        }

        /// Rows of rounded shingle tiles, near-white to be tinted.
        public static Texture2D Shingles(string name, int rows, int cols, float seed)
        {
            return Save(Gen((x, y) =>
            {
                float fy = y / (float)S * rows;
                int r = Mathf.FloorToInt(fy);
                float ly = fy - r;
                float fx = x / (float)S * cols + (r % 2) * 0.5f;
                int c = Mathf.FloorToInt(fx);
                float lx = fx - c;
                // rounded bottom edge of each tile
                float dx = (lx - 0.5f) * 2f;
                float curve = 0.18f * (1 - dx * dx);
                float edge = ly - (0.0f - curve + 0.18f);
                float tone = 0.85f + Hash(((c % cols) + cols) % cols, r, (int)seed) * 0.15f;
                float v = tone * Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 0.12f, edge)) * (0.92f + 0.12f * ly);
                float side = Mathf.SmoothStep(0f, 0.04f, lx) * Mathf.SmoothStep(1f, 0.96f, lx);
                v *= Mathf.Lerp(0.75f, 1f, side);
                return new Color(v, v, v, 1);
            }), name);
        }
    }
}
