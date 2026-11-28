// Wickwood - needle-felt texture generation.
// T_FeltFibers: tileable fibre detail. R,G = surface normal (x,y), B = fibre brightness, A = soft low-frequency blotches.
// Ground textures: mossy felt patches + earthy felt paths, each with a matching normal map for the terrain.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWFeltTex
    {
        const int N = 256;

        static float[] FiberHeight(int size, int fibers, int seed, float lenMin, float lenMax)
        {
            var h = new float[size * size];
            var r = new System.Random(seed);
            float R() => (float)r.NextDouble();
            for (int f = 0; f < fibers; f++)
            {
                float x = R() * size, y = R() * size, a = R() * Mathf.PI * 2f, len = Mathf.Lerp(lenMin, lenMax, R());
                float curve = (R() - 0.5f) * 0.08f, w = 0.6f + R() * 0.7f, amp = 0.35f + R() * 0.65f;
                int steps = Mathf.CeilToInt(len * 2);
                for (int s = 0; s < steps; s++)
                {
                    a += curve;
                    x += Mathf.Cos(a) * 0.5f; y += Mathf.Sin(a) * 0.5f;
                    float fade = Mathf.Sin(s / (float)steps * Mathf.PI);
                    for (int oy = -2; oy <= 2; oy++)
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            int ix = (int)Mathf.Floor(x) + ox, iy = (int)Mathf.Floor(y) + oy;
                            float d = new Vector2(ix + 0.5f - x, iy + 0.5f - y).magnitude;
                            int px = ((ix % size) + size) % size, py = ((iy % size) + size) % size;
                            float k = Mathf.Clamp01(1f - d / w);
                            h[py * size + px] = Mathf.Max(h[py * size + px], k * k * amp * fade);
                        }
                }
            }
            // soften once (wool is fuzzy, not sharp)
            var o = new float[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    float s = 0; for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++) s += h[((y + oy + size) % size) * size + ((x + ox + size) % size)] * (ox == 0 && oy == 0 ? 4 : 1);
                    o[y * size + x] = s / 12f;
                }
            return o;
        }

        static float TileNoise(float x, float y, float period, float seed)
        {
            float fx = x / N, fy = y / N, px = fx * period, py = fy * period;
            float N0(float a, float b) => Mathf.PerlinNoise(a + seed, b + seed * 0.71f);
            return Mathf.Lerp(Mathf.Lerp(N0(px, py), N0(px - period, py), fx), Mathf.Lerp(N0(px, py - period), N0(px - period, py - period), fx), fy);
        }

        static Texture2D Save(Color[] px, int size, string name, bool linear)
        {
            WWPaths.Ensure(WWPaths.Tex);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, linear);
            tex.SetPixels(px); tex.Apply();
            string path = WWPaths.Tex + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.anisoLevel = 4; imp.filterMode = FilterMode.Trilinear;
            imp.sRGBTexture = !linear; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// The shared fibre detail used by the felt shader.
        public static Texture2D Fibers()
        {
            var h = FiberHeight(N, 2600, 7, 5f, 16f);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float c = h[y * N + x];
                    float dx = h[y * N + (x + 1) % N] - h[y * N + (x + N - 1) % N];
                    float dy = h[((y + 1) % N) * N + x] - h[((y + N - 1) % N) * N + x];
                    var n = new Vector3(-dx * 3f, -dy * 3f, 1f).normalized;
                    float blot = TileNoise(x, y, 3, 11) * 0.6f + TileNoise(x, y, 7, 23) * 0.4f;
                    px[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, Mathf.Clamp01(c * 1.6f), blot);
                }
            return Save(px, N, "T_FeltFibers", true);
        }

        /// Felt ground texture (sRGB colour) + its normal map, from a set of colours blended by soft blotches.
        public static (Texture2D col, Texture2D nrm) Ground(string name, Color[] cols, int seed, float fiberContrast = 0.22f, float pebbles = 0f)
        {
            var h = FiberHeight(N, 3200, seed, 4f, 12f);
            var pc = new Color[N * N]; var pn = new Color[N * N];
            var r = new System.Random(seed);
            // a few soft "felt balls" (pebbles / moss lumps)
            var balls = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < pebbles; i++) balls.Add(new Vector3((float)r.NextDouble() * N, (float)r.NextDouble() * N, 4f + (float)r.NextDouble() * 6f));
            var hb = new float[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float b = 0;
                    foreach (var p in balls)
                    {
                        float dx = Mathf.Abs(x - p.x); dx = Mathf.Min(dx, N - dx); float dy = Mathf.Abs(y - p.y); dy = Mathf.Min(dy, N - dy);
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / p.z; if (d < 1) b = Mathf.Max(b, Mathf.Sqrt(1 - d * d));
                    }
                    hb[y * N + x] = b;
                }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float t = TileNoise(x, y, 4, seed) * 0.65f + TileNoise(x, y, 11, seed + 5) * 0.35f;
                    float tt = Mathf.Clamp01((t - 0.3f) / 0.4f) * (cols.Length - 1);
                    int i0 = Mathf.Min((int)tt, cols.Length - 2); Color c = Color.Lerp(cols[i0], cols[i0 + 1], Mathf.SmoothStep(0, 1, tt - i0));
                    float fib = h[y * N + x];
                    c *= 1f - fiberContrast + fiberContrast * 2f * Mathf.Clamp01(fib * 1.8f);
                    float ball = hb[y * N + x];
                    if (ball > 0) c = Color.Lerp(c, c * 1.12f, ball);
                    c.a = 1; pc[y * N + x] = c;
                    float hh(int xx, int yy) => h[((yy + N) % N) * N + (xx + N) % N] + hb[((yy + N) % N) * N + (xx + N) % N] * 2f;
                    float dX = hh(x + 1, y) - hh(x - 1, y), dY = hh(x, y + 1) - hh(x, y - 1);
                    var n = new Vector3(-dX * 2.5f, -dY * 2.5f, 1f).normalized;
                    pn[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1);
                }
            var col = Save(pc, N, name, false);
            var nrm = Save(pn, N, name + "_N", true);
            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(nrm));
            imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport();
            return (col, AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(nrm)));
        }

        /// Cream felt patch with a stitched border for UI panels and buttons (white, tinted by the UI colour).
        public static void UIPatch(string name, int size = 96, int radius = 34)
        {
            var px = new Color[size * size];
            var h = FiberHeight(size, 900, 3, 3f, 8f);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude;
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    float v = 0.95f + h[(y % size) * size + x % size] * 0.12f;
                    float edge = radius - d; // distance from the outer edge
                    // dashed running stitch 9px in from the edge
                    if (edge > 8f && edge < 10.5f)
                    {
                        float along = (x < radius || x > size - radius) && (y < radius || y > size - radius) ? Mathf.Atan2(y - cy, x - cx) * radius : (x < radius || x > size - radius ? y : x);
                        if (Mathf.Repeat(along, 9f) < 5f) v *= 0.72f;
                    }
                    if (edge < 2.5f) v *= 0.9f;
                    px[y * size + x] = new Color(v, v, v, a);
                }
            WWPaths.Ensure(WWPaths.Tex);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            string path = WWPaths.Tex + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.mipmapEnabled = false; imp.alphaIsTransparency = true;
            imp.spriteBorder = new Vector4(radius, radius, radius, radius); imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
    }
}
