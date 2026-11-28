// Wickwood editor toolkit - procedural stylized mesh generators.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wickwood.EditorTools
{
    public static class WWMeshGen
    {
        /// When > 0, Blob() adds this many soft wool puffs (cloud-like foliage). Set around foliage builds only.
        public static int Lumps = 0;

        // ---------- noise ----------
        public static float Noise3(Vector3 p)
        {
            float a = Mathf.PerlinNoise(p.x + 13.1f, p.y + 7.3f);
            float b = Mathf.PerlinNoise(p.y + 31.7f, p.z + 11.3f);
            float c = Mathf.PerlinNoise(p.z + 71.1f, p.x + 5.9f);
            return (a + b + c) / 1.5f - 1f; // roughly -1..1
        }

        // ---------- utilities ----------
        /// Flip any triangle whose geometric normal disagrees with its vertex normals.
        public static void FixWinding(Mesh m)
        {
            var v = m.vertices; var n = m.normals;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 g = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    Vector3 vn = n[t[i]] + n[t[i + 1]] + n[t[i + 2]];
                    if (Vector3.Dot(g, vn) < 0) { int tmp = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = tmp; }
                }
                m.SetTriangles(t, s);
            }
        }

        static Mesh Finish(Mesh m, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, bool fix = true)
        {
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            if (fix) FixWinding(m);
            m.RecalculateBounds();
            return m;
        }

        // ---------- icosphere / blobs ----------
        public static Mesh Icosphere(int subdiv)
        {
            float tt = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, tt, 0), new Vector3(1, tt, 0), new Vector3(-1, -tt, 0), new Vector3(1, -tt, 0),
                new Vector3(0, -1, tt), new Vector3(0, 1, tt), new Vector3(0, -1, -tt), new Vector3(0, 1, -tt),
                new Vector3(tt, 0, -1), new Vector3(tt, 0, 1), new Vector3(-tt, 0, -1), new Vector3(-tt, 0, 1)
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            var tris = new List<int> {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                if (cache.TryGetValue(key, out int r)) return r;
                verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
                cache[key] = verts.Count - 1; return verts.Count - 1;
            }
            for (int s = 0; s < subdiv; s++)
            {
                var nt = new List<int>();
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = Mid(tris[i], tris[i + 1]), b = Mid(tris[i + 1], tris[i + 2]), c = Mid(tris[i + 2], tris[i]);
                    nt.AddRange(new[] { tris[i], a, c, tris[i + 1], b, a, tris[i + 2], c, b, a, b, c });
                }
                tris = nt;
            }
            var uv = new List<Vector2>();
            foreach (var p in verts) uv.Add(new Vector2(0.5f + Mathf.Atan2(p.z, p.x) / (2 * Mathf.PI), p.y * 0.5f + 0.5f));
            var m = new Mesh { name = "Icosphere" };
            return Finish(m, verts, new List<Vector3>(verts), uv, tris);
        }

        /// Soft, lumpy rounded blob (foliage, bushes, rocks). Unit radius before noise.
        public static Mesh Blob(int seed, int subdiv = 3, float noiseAmp = 0.12f, float noiseFreq = 1.6f, float flattenBottom = 0f)
        {
            var m = Icosphere(subdiv);
            var v = m.vertices;
            var off = new Vector3(seed * 3.17f, seed * 1.71f, seed * 2.39f);
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i];
                float n = Noise3(d * noiseFreq + off) + 0.5f * Noise3(d * noiseFreq * 2.3f + off * 1.7f);
                Vector3 p = d * (1f + noiseAmp * n);
                if (flattenBottom > 0f && p.y < -flattenBottom) p.y = Mathf.Lerp(p.y, -flattenBottom, 0.8f);
                v[i] = p;
            }
            if (Lumps > 0 && subdiv >= 2)
            {
                // cloud-like wool puffs: a few soft bumps, mostly on the upper half
                var rnd = new System.Random(seed * 7919 + 13);
                var dirs = new Vector3[Lumps]; var rad = new float[Lumps]; var hgt = new float[Lumps];
                for (int k = 0; k < Lumps; k++)
                {
                    float th = (float)rnd.NextDouble() * Mathf.PI * 2f, y = Mathf.Lerp(-0.35f, 0.95f, (float)rnd.NextDouble());
                    float r = Mathf.Sqrt(1 - y * y); dirs[k] = new Vector3(Mathf.Cos(th) * r, y, Mathf.Sin(th) * r);
                    rad[k] = Mathf.Lerp(0.32f, 0.62f, (float)rnd.NextDouble()); hgt[k] = Mathf.Lerp(0.07f, 0.16f, (float)rnd.NextDouble());
                }
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 d = v[i].normalized; float add = 0;
                    for (int k = 0; k < Lumps; k++)
                    {
                        float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, dirs[k]), -1f, 1f));
                        float t = Mathf.Clamp01(1f - ang / rad[k]);
                        add = Mathf.Max(add, hgt[k] * t * t * (3f - 2f * t));
                    }
                    v[i] += d * add;
                }
            }
            m.vertices = v;
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.name = "Blob_" + seed;
            return m;
        }

        /// Cloud-like felt puff: a cluster of soft rounded lobes (like balls of wool pressed together),
        /// with tiny handmade wobble. Same signature as Blob so it can replace it for foliage.
        public static Mesh Puffy(int seed, int subdiv = 3, float noiseAmp = 0.12f, float noiseFreq = 1.6f, float flattenBottom = 0f)
        {
            var m = Icosphere(subdiv);
            var v = m.vertices;
            var r = new System.Random(seed * 7919 + 13);
            int lobes = 9 + r.Next(4);
            var dirs = new Vector3[lobes]; var size = new float[lobes]; var height = new float[lobes];
            for (int k = 0; k < lobes; k++)
            {
                float u = (float)r.NextDouble() * 2f - 1f, a = (float)r.NextDouble() * Mathf.PI * 2f;
                u = Mathf.Lerp(u, Mathf.Abs(u), 0.6f); // more lobes on top and sides than underneath
                float q = Mathf.Sqrt(1 - u * u);
                dirs[k] = new Vector3(q * Mathf.Cos(a), u, q * Mathf.Sin(a));
                size[k] = 0.42f + (float)r.NextDouble() * 0.28f;   // angular radius (radians)
                height[k] = 0.16f + (float)r.NextDouble() * 0.12f;
            }
            var off = new Vector3(seed * 3.17f, seed * 1.71f, seed * 2.39f);
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i];
                float best = 0f, sum = 0f;
                for (int k = 0; k < lobes; k++)
                {
                    float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, dirs[k]), -1f, 1f));
                    float t = Mathf.Clamp01(1f - ang / size[k]);
                    float b = Mathf.Sqrt(t * (2f - t)) * height[k];   // round cap profile
                    sum += b * b; best = Mathf.Max(best, b);
                }
                float lump = Mathf.Lerp(best, Mathf.Sqrt(sum), 0.35f);
                float wob = Noise3(d * noiseFreq * 2.2f + off) * noiseAmp * 0.25f;
                Vector3 p = d * (0.84f + lump + wob);
                if (flattenBottom > 0f && p.y < -flattenBottom) p.y = Mathf.Lerp(p.y, -flattenBottom, 0.8f);
                v[i] = p;
            }
            m.vertices = v;
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.name = "Puffy_" + seed;
            return m;
        }

        // ---------- lathe (surface of revolution) ----------
        /// profile: (radius, height) pairs from bottom to top. Repeat a point to create a hard edge.
        public static Mesh Lathe(Vector2[] prof, int seg = 24)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int count = prof.Length;
            float[] vlen = new float[count];
            for (int i = 1; i < count; i++) vlen[i] = vlen[i - 1] + Vector2.Distance(prof[i], prof[i - 1]);
            bool StartsRun(int i) => i == 0 || (prof[i] - prof[i - 1]).sqrMagnitude < 1e-8f;
            bool EndsRun(int i) => i == count - 1 || (prof[i + 1] - prof[i]).sqrMagnitude < 1e-8f;
            for (int i = 0; i < count; i++)
            {
                Vector2 tan;
                if (StartsRun(i) && EndsRun(i)) tan = Vector2.up;
                else if (StartsRun(i)) tan = prof[i + 1] - prof[i];
                else if (EndsRun(i)) tan = prof[i] - prof[i - 1];
                else tan = prof[i + 1] - prof[i - 1];
                Vector2 n2 = new Vector2(tan.y, -tan.x).normalized;
                for (int j = 0; j <= seg; j++)
                {
                    float a = j / (float)seg * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    v.Add(new Vector3(prof[i].x * c, prof[i].y, prof[i].x * s));
                    n.Add(new Vector3(n2.x * c, n2.y, n2.x * s));
                    uv.Add(new Vector2(j / (float)seg, vlen[i]));
                }
            }
            int row = seg + 1;
            for (int i = 0; i < count - 1; i++)
            {
                if (EndsRun(i)) continue;
                for (int j = 0; j < seg; j++)
                {
                    int A = i * row + j, B = A + 1, C = A + row, D = C + 1;
                    t.Add(A); t.Add(C); t.Add(D); t.Add(A); t.Add(D); t.Add(B);
                }
            }
            return Finish(new Mesh { name = "Lathe" }, v, n, uv, t);
        }

        public static Mesh Cylinder(float rBottom, float rTop, float h, int seg = 16, bool caps = true)
        {
            var p = new List<Vector2>();
            if (caps) { p.Add(new Vector2(0, 0)); p.Add(new Vector2(rBottom, 0)); }
            p.Add(new Vector2(rBottom, 0)); p.Add(new Vector2(rTop, h));
            if (caps) { p.Add(new Vector2(rTop, h)); p.Add(new Vector2(0, h)); }
            return Lathe(p.ToArray(), seg);
        }

        public static Mesh Cone(float r, float h, int seg = 16)
        {
            return Lathe(new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r, 0), new Vector2(0, h) }, seg);
        }

        // ---------- swept tube ----------
        public static Mesh Tube(Vector3[] path, float[] radii, int sides = 10, bool capStart = true, bool capEnd = true)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int count = path.Length;
            Vector3 prevT = (path[1] - path[0]).normalized;
            Vector3 normal = Vector3.Cross(prevT, Mathf.Abs(prevT.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            float len = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 tan = i == 0 ? path[1] - path[0] : i == count - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1];
                tan.Normalize();
                // parallel transport
                Quaternion q = Quaternion.FromToRotation(prevT, tan);
                normal = (q * normal).normalized; prevT = tan;
                Vector3 bin = Vector3.Cross(tan, normal).normalized;
                if (i > 0) len += Vector3.Distance(path[i], path[i - 1]);
                for (int j = 0; j <= sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    Vector3 dir = normal * Mathf.Cos(a) + bin * Mathf.Sin(a);
                    v.Add(path[i] + dir * radii[i]); n.Add(dir); uv.Add(new Vector2(j / (float)sides, len));
                }
            }
            int row = sides + 1;
            for (int i = 0; i < count - 1; i++)
                for (int j = 0; j < sides; j++)
                {
                    int A = i * row + j, B = A + 1, C = A + row, D = C + 1;
                    t.Add(A); t.Add(C); t.Add(D); t.Add(A); t.Add(D); t.Add(B);
                }
            void Cap(int ring, Vector3 center, Vector3 dirN)
            {
                int c = v.Count; v.Add(center); n.Add(dirN); uv.Add(new Vector2(0.5f, 0.5f));
                int s0 = v.Count;
                for (int j = 0; j <= sides; j++) { v.Add(v[ring * row + j]); n.Add(dirN); uv.Add(new Vector2(0.5f, 0.5f)); }
                for (int j = 0; j < sides; j++) { t.Add(c); t.Add(s0 + j); t.Add(s0 + j + 1); }
            }
            if (capStart && radii[0] > 0.0001f) Cap(0, path[0], -(path[1] - path[0]).normalized);
            if (capEnd && radii[count - 1] > 0.0001f) Cap(count - 1, path[count - 1], (path[count - 1] - path[count - 2]).normalized);
            return Finish(new Mesh { name = "Tube" }, v, n, uv, t);
        }

        /// Smooth curve through control points (Catmull-Rom), returning 'steps' points per segment.
        public static Vector3[] Curve(Vector3[] ctrl, int steps = 6)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < ctrl.Length - 1; i++)
            {
                Vector3 p0 = ctrl[Mathf.Max(i - 1, 0)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Mathf.Min(i + 2, ctrl.Length - 1)];
                for (int s = 0; s < steps; s++)
                {
                    float u = s / (float)steps;
                    o.Add(0.5f * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (-p0 + 3 * p1 - 3 * p2 + p3) * u * u * u));
                }
            }
            o.Add(ctrl[ctrl.Length - 1]);
            return o.ToArray();
        }

        public static float[] Taper(int count, float r0, float r1)
        {
            var r = new float[count];
            for (int i = 0; i < count; i++) r[i] = Mathf.Lerp(r0, r1, i / (float)(count - 1));
            return r;
        }

        // ---------- triangular prism (gable walls) ----------
        /// Triangle (base 'width' along X, apex 'rise' up) extruded 'thick' along Z, base centred at origin.
        public static Mesh TrianglePrism(float width, float rise, float thick)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float hw = width * 0.5f, hz = thick * 0.5f;
            Vector3 a = new Vector3(-hw, 0, 0), b = new Vector3(hw, 0, 0), c = new Vector3(0, rise, 0);
            void Tri(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 nn)
            {
                int i = v.Count; v.Add(p0); v.Add(p1); v.Add(p2); n.Add(nn); n.Add(nn); n.Add(nn);
                uv.Add(new Vector2(p0.x, p0.y)); uv.Add(new Vector2(p1.x, p1.y)); uv.Add(new Vector2(p2.x, p2.y));
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }
            void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 nn)
            {
                int i = v.Count; v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3); for (int k = 0; k < 4; k++) n.Add(nn);
                float l = Vector3.Distance(p0, p1);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(l, 0)); uv.Add(new Vector2(l, thick)); uv.Add(new Vector2(0, thick));
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            Vector3 f = Vector3.back * hz, k2 = Vector3.forward * hz;
            Tri(a + f, b + f, c + f, Vector3.back);
            Tri(a + k2, b + k2, c + k2, Vector3.forward);
            Quad(a + f, b + f, b + k2, a + k2, Vector3.down);
            Vector3 nl = new Vector3(-rise, hw, 0).normalized, nr = new Vector3(rise, hw, 0).normalized;
            Quad(a + f, c + f, c + k2, a + k2, nl);
            Quad(b + f, c + f, c + k2, b + k2, nr);
            return Finish(new Mesh { name = "Prism" }, v, n, uv, t);
        }

        // ---------- box with metre-scaled UVs ----------
        public static Mesh Box(Vector3 size, float bevel = 0f)
        {
            if (bevel > 0f) return RoundedBox(size, bevel);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 h = size * 0.5f;
            void Face(Vector3 nrm, Vector3 u, Vector3 w, float su, float sw)
            {
                int b = v.Count; Vector3 c = Vector3.Scale(nrm, h);
                Vector3 hu = u * su * 0.5f, hw = w * sw * 0.5f;
                v.Add(c - hu - hw); v.Add(c + hu - hw); v.Add(c + hu + hw); v.Add(c - hu + hw);
                for (int k = 0; k < 4; k++) n.Add(nrm);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(su, 0)); uv.Add(new Vector2(su, sw)); uv.Add(new Vector2(0, sw));
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
            Face(Vector3.forward, Vector3.right, Vector3.up, size.x, size.y);
            Face(Vector3.back, Vector3.right, Vector3.up, size.x, size.y);
            Face(Vector3.right, Vector3.forward, Vector3.up, size.z, size.y);
            Face(Vector3.left, Vector3.forward, Vector3.up, size.z, size.y);
            Face(Vector3.up, Vector3.right, Vector3.forward, size.x, size.z);
            Face(Vector3.down, Vector3.right, Vector3.forward, size.x, size.z);
            return Finish(new Mesh { name = "Box" }, v, n, uv, t);
        }

        /// Box with softly rounded edges (deformed sphere-cube), for chunky stylized props.
        public static Mesh RoundedBox(Vector3 size, float radius, int seg = 3)
        {
            var baseM = Icosphere(3);
            var v = baseM.vertices; var nn = new Vector3[v.Length]; var uv = new Vector2[v.Length];
            Vector3 inner = size * 0.5f - Vector3.one * radius;
            inner = Vector3.Max(inner, Vector3.zero);
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i];
                // push direction toward cube shape
                float mx = Mathf.Max(Mathf.Abs(d.x), Mathf.Max(Mathf.Abs(d.y), Mathf.Abs(d.z)));
                Vector3 cube = d / mx; // on unit cube surface
                Vector3 core = Vector3.Scale(cube, inner);
                Vector3 dir = d.normalized;
                v[i] = core + dir * radius;
                nn[i] = dir;
                uv[i] = new Vector2(v[i].x + v[i].z, v[i].y + v[i].z);
            }
            baseM.vertices = v; baseM.uv = uv; baseM.RecalculateNormals(); baseM.RecalculateBounds();
            baseM.name = "RoundedBox";
            return baseM;
        }

        // ---------- torus ----------
        public static Mesh Torus(float R, float r, int segU = 24, int segV = 10, float arc = 360f)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= segU; i++)
            {
                float a = i / (float)segU * arc * Mathf.Deg2Rad;
                Vector3 c = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0); // ring in XY plane (arch-friendly)
                Vector3 radial = c.normalized;
                for (int j = 0; j <= segV; j++)
                {
                    float b = j / (float)segV * Mathf.PI * 2f;
                    Vector3 d = radial * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(c + d * r); n.Add(d); uv.Add(new Vector2(i / (float)segU, j / (float)segV));
                }
            }
            int row = segV + 1;
            for (int i = 0; i < segU; i++)
                for (int j = 0; j < segV; j++)
                {
                    int A = i * row + j, B = A + 1, C = A + row, D = C + 1;
                    t.Add(A); t.Add(C); t.Add(D); t.Add(A); t.Add(D); t.Add(B);
                }
            return Finish(new Mesh { name = "Torus" }, v, n, uv, t);
        }

        // ---------- disc ----------
        public static Mesh Disc(float r, int seg = 32, float notchDeg = 0f)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            v.Add(Vector3.zero); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 0.5f));
            float start = notchDeg * 0.5f * Mathf.Deg2Rad, end = (360f - notchDeg * 0.5f) * Mathf.Deg2Rad;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(start, end, i / (float)seg);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                v.Add(p); n.Add(Vector3.up); uv.Add(new Vector2(p.x / (2 * r) + 0.5f, p.z / (2 * r) + 0.5f));
            }
            for (int i = 1; i <= seg; i++) { t.Add(0); t.Add(i); t.Add(i + 1); }
            return Finish(new Mesh { name = "Disc" }, v, n, uv, t);
        }

        // ---------- grass tuft (double sided blades) ----------
        public static Mesh GrassTuft(int seed, int blades = 7, float height = 0.45f)
        {
            var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int b = 0; b < blades; b++)
            {
                float ang = R() * Mathf.PI * 2f;
                float rad = R() * 0.12f;
                Vector3 basePos = new Vector3(Mathf.Cos(ang) * rad, 0, Mathf.Sin(ang) * rad);
                float h = height * (0.55f + R() * 0.6f);
                float w = 0.05f + R() * 0.05f;
                float face = R() * Mathf.PI * 2f;
                Vector3 side = new Vector3(Mathf.Cos(face), 0, Mathf.Sin(face));
                Vector3 lean = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * h * (0.15f + R() * 0.3f);
                Vector3 p0 = basePos - side * w, p1 = basePos + side * w, p2 = basePos + Vector3.up * h + lean;
                Vector3 fn = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                for (int s = 0; s < 2; s++)
                {
                    Vector3 nn = ((s == 0 ? fn : -fn) * 0.35f + Vector3.up * 0.65f).normalized;
                    int i0 = v.Count;
                    v.Add(p0); v.Add(p1); v.Add(p2);
                    n.Add(nn); n.Add(nn); n.Add(nn);
                    uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0.5f, 1));
                    if (s == 0) { t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); } else { t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); }
                }
            }
            return Finish(new Mesh { name = "GrassTuft" }, v, n, uv, t, false);
        }
    }
}
