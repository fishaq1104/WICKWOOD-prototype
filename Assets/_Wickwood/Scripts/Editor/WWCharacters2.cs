// Wickwood - the rest of the cast from the design sheets: Bramble, Fen, Pip, Rook and the four village residents.
using UnityEngine;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static partial class WWCharacters
    {
        static partial void BuildMoreImpl() { Bramble(); Fen(); Pip(); Rook(); Residents(); }

        static Matrix4x4 TRS(Vector3 p, Quaternion r, Vector3 s) => Matrix4x4.TRS(p, r, s);

        /// Points spread evenly over an ellipsoid (golden spiral); keep(dir) filters which ones are used.
        static void Spread(int n, System.Action<Vector3> each)
        {
            float ga = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < n; i++)
            {
                float y = 1f - (i + 0.5f) / n * 2f, r = Mathf.Sqrt(1f - y * y), a = ga * i;
                each(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
            }
        }

        static void Feet(Transform root, string id, string col, float sx = 0.07f, float size = 0.06f)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                var f = New(); f.Add(ball, Vector3.zero, Vector3.zero, new Vector3(size, size * 0.8f, size * 1.25f), col);
                Part(root, id, s < 0 ? "FootL" : "FootR", f, new Vector3(s * sx, size * 0.75f, -0.02f));
            }
        }

        static void Life(GameObject root, float bob, float sway, float look, bool floats)
        {
            var fb = root.AddComponent<Wickwood.WWFloatBob>();
            fb.bobHeight = bob; fb.bobSpeed = floats ? 1.4f : 1.9f; fb.swayDegrees = sway; fb.breathe = floats ? 0.012f : 0.025f; fb.lookDegrees = look;
            var b = root.GetComponentInChildren<MeshRenderer>().bounds; // one shared friendly collider for talking / bumping
            var cc = root.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, b.size.y * 0.5f, 0); cc.height = b.size.y; cc.radius = Mathf.Max(b.extents.x, b.extents.z) * 0.8f;
        }

        // ================================================================ BRAMBLE - anxious hedgehog gardener (~0.65 m)
        static void Bramble()
        {
            const string id = "Bramble";
            var root = new GameObject("Bramble"); var body = Empty(root.transform, "Body", Vector3.zero);
            var md = New();
            md.Add(ball, new Vector3(0, 0.27f, 0.01f), Vector3.zero, new Vector3(0.19f, 0.22f, 0.17f), "hog_fur");
            md.Add(ball, new Vector3(0, 0.25f, -0.1f), Vector3.zero, new Vector3(0.14f, 0.16f, 0.08f), "hog_belly");
            // head with a soft snout
            var hc = new Vector3(0, 0.5f, -0.01f);
            md.Add(ballHi, hc, Vector3.zero, new Vector3(0.18f, 0.165f, 0.16f), "hog_fur");
            md.Add(ball, hc + new Vector3(0, -0.04f, -0.13f), Vector3.zero, new Vector3(0.07f, 0.055f, 0.06f), "hog_belly");
            md.Add(dot, hc + new Vector3(0, -0.025f, -0.19f), Vector3.zero, new Vector3(0.025f, 0.02f, 0.018f), "hog_spine", false);
            Face(md, hc + new Vector3(0, 0.02f, 0), 0.17f, hc.z - 0.15f, 1.1f, "none");
            foreach (float sx in new[] { -1f, 1f }) md.Add(ball, hc + new Vector3(sx * 0.13f, 0.12f, 0.02f), Vector3.zero, new Vector3(0.045f, 0.045f, 0.03f), "hog_fur");
            // brown spines over the back of body and head
            Spread(150, d =>
            {
                if (d.z < -0.15f || d.y < -0.55f) return;
                var c = d.y > 0.25f ? hc + Vector3.Scale(d, new Vector3(0.17f, 0.16f, 0.15f)) : new Vector3(0, 0.3f, 0.02f) + Vector3.Scale(d, new Vector3(0.2f, 0.24f, 0.18f));
                var dir = (d + new Vector3(0, -0.15f, 0.35f)).normalized;
                md.Add(G.Cone(0.045f, 0.13f, 6), TRS(c, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one), (Mathf.Abs(d.x * 7 + d.y * 3) % 1f) > 0.5f ? "hog_spine" : "trunk_dark");
            });
            // leaf hat, sage scarf, moss apron with a flower pouch
            Leaf(md, hc + new Vector3(0.01f, 0.17f, -0.02f), new Vector3(-12, 20, 8), 0.24f, "cloak_leaf", 0.95f);
            md.Add(G.Tube(new[] { hc + new Vector3(0, 0.17f, 0.08f), hc + new Vector3(0, 0.21f, 0.11f) }, new[] { 0.01f, 0.008f }, 5), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            md.Add(G.Torus(0.13f, 0.035f, 18, 6), new Vector3(0, 0.39f, -0.01f), new Vector3(90, 0, 0), new Vector3(1f, 1f, 0.9f), "sage");
            md.Add(ball, new Vector3(0.04f, 0.36f, -0.15f), new Vector3(0, 0, 30), new Vector3(0.06f, 0.035f, 0.03f), "sage");
            md.Add(G.RoundedBox(new Vector3(0.24f, 0.18f, 0.04f), 0.03f), new Vector3(0, 0.2f, -0.155f), new Vector3(-8, 0, 0), Vector3.one, "cloak_leaf");
            md.Add(G.RoundedBox(new Vector3(0.12f, 0.08f, 0.04f), 0.02f), new Vector3(0, 0.16f, -0.18f), new Vector3(-8, 0, 0), Vector3.one, "pip_moss");
            md.Add(dot, new Vector3(0, 0.165f, -0.205f), Vector3.zero, new Vector3(0.025f, 0.025f, 0.01f), "flower_yellow", false);
            foreach (float sx in new[] { -1f, 1f }) md.Add(ball, new Vector3(sx * 0.07f, 0.36f, -0.16f), Vector3.zero, Vector3.one * 0.045f, "hog_fur"); // paws clutching the scarf
            md.Add(G.Torus(0.04f, 0.012f, 10, 4, 180f), hc + new Vector3(0, -0.085f, -0.165f), Vector3.zero, Vector3.one, "ink", false); // small worried mouth
            Part(body.transform, id, "Model", md, Vector3.zero);
            Feet(root.transform, id, "hog_fur", 0.08f, 0.055f);
            Life(root, 0.012f, 2f, 15f, false);
            Save(root, "Bramble");
        }

        // ================================================================ FEN - grove keeper sprite, leafy hair (~0.6 m, floats)
        static void Fen()
        {
            const string id = "Fen";
            var root = new GameObject("Fen"); var body = Empty(root.transform, "Body", new Vector3(0, 0.08f, 0));
            var md = New();
            // leaf dress: overlapping leaves in a bell
            md.Add(G.Lathe(new[] { new Vector2(0, 0.3f), new Vector2(0.09f, 0.29f), new Vector2(0.14f, 0.18f), new Vector2(0.15f, 0.06f), new Vector2(0, 0.06f) }, 18), Vector3.zero, Vector3.zero, Vector3.one, "fen_leaf");
            for (int i = 0; i < 9; i++) { float a = i / 9f * 360f; Leaf(md, Quaternion.Euler(0, a, 0) * new Vector3(0, 0.06f, 0.13f), new Vector3(70, a, 0), 0.12f, i % 2 == 0 ? "fen_moss" : "fen_leaf", 0.7f); }
            // face + big leafy hair dome
            var hc = new Vector3(0, 0.43f, 0);
            md.Add(ballHi, hc, Vector3.zero, new Vector3(0.15f, 0.14f, 0.14f), "sprite_face");
            Face(md, hc + new Vector3(0, -0.01f, 0), 0.15f, -0.135f, 1.15f);
            Spread(46, d =>
            {
                if (d.z < -0.35f && d.y < 0.55f) return; // keep the face clear
                var p = hc + Vector3.Scale(d, new Vector3(0.17f, 0.16f, 0.16f)) + new Vector3(0, 0.02f, 0.02f);
                var leafDir = (d + Vector3.down * 0.9f).normalized;
                md.Add(leafMesh, TRS(p, Quaternion.LookRotation(leafDir, d), new Vector3(0.075f, 0.02f, 0.12f)), d.y > 0.3f ? "fen_moss" : "fen_leaf");
            });
            // curly sprout with a cream flower
            var sp = G.Curve(new[] { hc + new Vector3(0, 0.15f, 0), hc + new Vector3(0, 0.24f, 0.01f), hc + new Vector3(0.05f, 0.27f, 0), hc + new Vector3(0.04f, 0.22f, 0) }, 4);
            md.Add(G.Tube(sp, G.Taper(sp.Length, 0.014f, 0.01f), 6), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            for (int i = 0; i < 6; i++) md.Add(ball, hc + new Vector3(0.09f, 0.13f, -0.07f) + Quaternion.Euler(0, 0, i * 60f) * new Vector3(0.03f, 0, 0), Vector3.zero, new Vector3(0.025f, 0.025f, 0.01f), "white");
            md.Add(dot, hc + new Vector3(0.09f, 0.13f, -0.08f), Vector3.zero, Vector3.one * 0.015f, "flower_yellow", false);
            // satchel
            md.Add(G.Torus(0.12f, 0.01f, 18, 4), new Vector3(0, 0.22f, 0), new Vector3(0, 0, 40), new Vector3(1.1f, 1f, 1.2f), "satchel", false);
            md.Add(G.RoundedBox(new Vector3(0.09f, 0.07f, 0.04f), 0.015f), new Vector3(0.1f, 0.14f, -0.11f), new Vector3(0, -30, 0), Vector3.one, "satchel");
            foreach (float sx in new[] { -1f, 1f }) Leaf(md, new Vector3(sx * 0.13f, 0.22f, -0.02f), new Vector3(0, 0, sx * -60), 0.09f, "fen_moss", 0.7f); // leaf hands
            Part(body.transform, id, "Model", md, Vector3.zero);
            Life(root, 0.06f, 4f, 25f, true);
            Save(root, "Fen");
        }

        // ================================================================ PIP - curious moss sprite (~0.95 m)
        // Smooth moss poncho + hood (clean edges, a scalloped hem and hood rim) over a cream body.
        static void Pip()
        {
            const string id = "Pip";
            var root = new GameObject("Pip"); var body = Empty(root.transform, "Body", Vector3.zero);
            var md = New();
            md.Add(ballHi, new Vector3(0, 0.3f, 0), Vector3.zero, new Vector3(0.2f, 0.24f, 0.18f), "tunic_cream");
            // moss poncho: a smooth bell from the neck to just below the chest
            md.Add(G.Lathe(new[] { new Vector2(0, 0.3f), new Vector2(0.2f, 0.238f), new Vector2(0.238f, 0.245f), new Vector2(0.232f, 0.32f), new Vector2(0.212f, 0.41f), new Vector2(0.16f, 0.5f), new Vector2(0.09f, 0.555f), new Vector2(0, 0.565f) }, 28),
                   new Vector3(0, 0, 0.01f), Vector3.zero, Vector3.one, "pip_moss");
            for (int i = 0; i < 16; i++) // soft scalloped hem
            {
                float a = i / 16f * Mathf.PI * 2f;
                md.Add(ball, new Vector3(Mathf.Sin(a) * 0.232f, 0.24f, 0.01f + Mathf.Cos(a) * 0.232f), new Vector3(0, a * Mathf.Rad2Deg, 0), new Vector3(0.05f, 0.032f, 0.04f), i % 2 == 0 ? "pip_moss2" : "pip_moss");
            }
            md.Add(dot, new Vector3(0, 0.485f, -0.17f), Vector3.zero, Vector3.one * 0.022f, "chest_gold", false); // clasp
            // head: smooth mossy hood round a cream face
            var hc = new Vector3(0, 0.68f, 0);
            md.Add(G.Blob(19, 3, 0.02f, 2f), hc + new Vector3(0, 0.02f, 0.04f), Vector3.zero, new Vector3(0.25f, 0.235f, 0.23f), "pip_moss");
            md.Add(ballHi, hc + new Vector3(0, -0.02f, -0.07f), Vector3.zero, new Vector3(0.17f, 0.15f, 0.13f), "tunic_cream");
            md.Add(G.Torus(0.138f, 0.017f, 28, 6), hc + new Vector3(0, -0.015f, -0.172f), Vector3.zero, new Vector3(1f, 0.93f, 1f), "pip_moss2"); // hood rim hides the seam
            foreach (float sx in new[] { -1f, 1f }) md.Add(ball, hc + new Vector3(sx * 0.165f, 0.16f, 0.05f), Vector3.zero, new Vector3(0.06f, 0.06f, 0.055f), "pip_moss2"); // round hood ears
            Face(md, hc + new Vector3(0, -0.02f, -0.07f), 0.17f, -0.195f, 1.1f);
            foreach (float sx in new[] { -1f, 1f }) for (int k = 0; k < 2; k++) md.Add(dot, hc + new Vector3(sx * (0.1f + k * 0.02f), -0.07f + k * 0.012f, -0.185f), Vector3.zero, Vector3.one * 0.007f, "satchel", false); // freckles
            // little moss sleeves with cream hands, teal bag on the hip
            foreach (float sx in new[] { -1f, 1f })
            {
                md.Add(ball, new Vector3(sx * 0.235f, 0.35f, -0.02f), new Vector3(0, 0, sx * 22), new Vector3(0.055f, 0.085f, 0.055f), "pip_moss");
                md.Add(ball, new Vector3(sx * 0.262f, 0.27f, -0.04f), Vector3.zero, Vector3.one * 0.042f, "tunic_cream");
            }
            md.Add(G.RoundedBox(new Vector3(0.12f, 0.1f, 0.06f), 0.025f), new Vector3(-0.17f, 0.17f, -0.07f), new Vector3(0, 35, 0), Vector3.one, "bag_teal");
            md.Add(G.RoundedBox(new Vector3(0.124f, 0.04f, 0.064f), 0.015f), new Vector3(-0.17f, 0.205f, -0.072f), new Vector3(0, 35, 0), Vector3.one, "boot");
            Part(body.transform, id, "Model", md, Vector3.zero);
            var sprout = New(); var sp = G.Curve(new[] { Vector3.zero, new Vector3(0, 0.07f, 0) }, 2);
            sprout.Add(G.Tube(sp, G.Taper(sp.Length, 0.014f, 0.012f), 6), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            Leaf(sprout, new Vector3(-0.06f, 0.09f, 0), new Vector3(0, 0, 25), 0.13f, "cloak_leaf", 0.6f);
            Leaf(sprout, new Vector3(0.06f, 0.09f, 0), new Vector3(0, 0, -25), 0.13f, "cloak_leaf", 0.6f);
            Part(body.transform, id, "Sprout", sprout, hc + new Vector3(0, 0.24f, 0.02f));
            Feet(root.transform, id, "tunic_cream", 0.08f, 0.06f);
            Life(root, 0.012f, 2.5f, 20f, false);
            Save(root, "Pip");
        }

        // ================================================================ ROOK - watchful teal sprite (~0.6 m, floats)
        static void Rook()
        {
            const string id = "Rook";
            var root = new GameObject("Rook"); var body = Empty(root.transform, "Body", new Vector3(0, 0.06f, 0));
            var md = New();
            var c = new Vector3(0, 0.28f, 0);
            md.Add(ballHi, c, Vector3.zero, new Vector3(0.2f, 0.26f, 0.19f), "rook_body");
            md.Add(ball, c + new Vector3(0, 0.03f, -0.12f), Vector3.zero, new Vector3(0.14f, 0.11f, 0.08f), "sprite_face");
            Face(md, c + new Vector3(0, 0.03f, 0), 0.14f, -0.195f, 1.2f);
            md.Add(G.Puffy(23, 2, 0.15f, 3f), c + new Vector3(0, 0.22f, 0.01f), Vector3.zero, new Vector3(0.14f, 0.06f, 0.13f), "pip_moss");
            Spread(10, d => { if (d.y < 0.1f) return; md.Add(dot, c + new Vector3(0, 0.22f, 0) + Vector3.Scale(d, new Vector3(0.12f, 0.05f, 0.11f)), Vector3.zero, Vector3.one * 0.018f, "flower_yellow", false); });
            md.Add(G.Tube(new[] { c + new Vector3(0, 0.26f, 0), c + new Vector3(0, 0.32f, 0) }, new[] { 0.012f, 0.01f }, 5), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            Leaf(md, c + new Vector3(-0.055f, 0.34f, 0), new Vector3(0, 0, 25), 0.12f, "rook_leaf", 0.6f);
            Leaf(md, c + new Vector3(0.055f, 0.34f, 0), new Vector3(0, 0, -25), 0.12f, "rook_leaf", 0.6f);
            foreach (float sx in new[] { -1f, 1f }) Leaf(md, c + new Vector3(sx * 0.2f, -0.03f, 0.02f), new Vector3(0, 0, sx * -70), 0.13f, "rook_leaf", 0.6f); // leaf wings
            md.Add(G.Torus(0.2f, 0.012f, 20, 4), c + new Vector3(0, -0.05f, 0), new Vector3(0, 0, 35), new Vector3(1f, 1f, 1f), "satchel", false);
            md.Add(G.RoundedBox(new Vector3(0.11f, 0.08f, 0.05f), 0.02f), c + new Vector3(-0.1f, -0.15f, -0.15f), new Vector3(0, 25, 0), Vector3.one, "satchel");
            Part(body.transform, id, "Model", md, Vector3.zero);
            Life(root, 0.05f, 3f, 30f, true);
            Save(root, "Rook");
        }

        // ================================================================ village residents (~0.6 m chibis)
        static void Residents()
        {
            Resident("Res_Gardener", "petal_red", "cloak_leaf", hat: 0, antennae: false, worried: true);   // pink flower on head, petal cape
            Resident("Res_BeeGold", "bee_gold", "bee_brown", hat: 1, antennae: true, worried: false);     // brown leaf hood, striped leaf cape
            Resident("Res_PathPlum", "hat_plum", "hat_plum", hat: 2, antennae: false, worried: true);      // plum leaf hat with flower
            Resident("Res_BeeBlue", "hat_blue", "hat_blue", hat: 3, antennae: true, worried: false);      // blue bucket hat
        }

        static void Resident(string id, string cape, string hood, int hat, bool antennae, bool worried)
        {
            var root = new GameObject(id); var body = Empty(root.transform, "Body", Vector3.zero);
            var md = New();
            md.Add(ball, new Vector3(0, 0.2f, 0), Vector3.zero, new Vector3(0.15f, 0.17f, 0.14f), "bear_tan");
            md.Add(ball, new Vector3(0, 0.18f, -0.08f), Vector3.zero, new Vector3(0.1f, 0.12f, 0.07f), "hog_belly");
            // petal / leaf cape round the shoulders
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(-140f, 140f, i / 7f);
                string col = id == "Res_BeeGold" ? (i % 2 == 0 ? "bee_gold" : "bee_brown") : (i % 3 == 0 ? "cloak_leaf2" : cape);
                Leaf(md, Quaternion.Euler(0, a, 0) * new Vector3(0, 0.26f, 0.12f), new Vector3(55, a, 0), 0.14f, col, 0.8f);
            }
            md.Add(dot, new Vector3(0, 0.31f, -0.13f), Vector3.zero, new Vector3(0.03f, 0.03f, 0.015f), hat == 1 ? "white" : "flower_pink", false); // collar flower
            var hc = new Vector3(0, 0.47f, 0);
            md.Add(ballHi, hc, Vector3.zero, new Vector3(0.17f, 0.155f, 0.15f), "mender_skin");
            Face(md, hc + new Vector3(0, -0.02f, 0), 0.16f, -0.143f, 1.15f, worried ? "worried" : "smile");
            if (hat == 2 || hat == 3) // soft curly bob: a smooth hair cap with small curls framing the face
            {
                md.Add(G.Blob(41, 3, 0.02f, 2f), hc + new Vector3(0, 0.025f, 0.035f), Vector3.zero, new Vector3(0.18f, 0.165f, 0.165f), "hair_brown");
                for (int i = -2; i <= 2; i++) // fringe
                    md.Add(ball, hc + new Vector3(i * 0.045f, 0.095f - Mathf.Abs(i) * 0.012f, -0.118f + Mathf.Abs(i) * 0.012f), Vector3.zero, new Vector3(0.042f, 0.036f, 0.036f), "hair_brown");
                foreach (float sx in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) // side curls by the cheeks
                    md.Add(ball, hc + new Vector3(sx * (0.158f - k * 0.004f), 0.03f - k * 0.045f, -0.04f + k * 0.012f), Vector3.zero, Vector3.one * (0.04f - k * 0.004f), "hair_brown");
            }
            switch (hat)
            {
                case 0: // olive leaf hood + big pink flower
                    md.Add(G.Blob(31, 2, 0.05f, 2.5f), hc + new Vector3(0, 0.05f, 0.04f), Vector3.zero, new Vector3(0.185f, 0.16f, 0.16f), hood);
                    for (int i = 0; i < 5; i++) md.Add(ball, hc + new Vector3(0.02f, 0.17f, -0.02f) + Quaternion.Euler(0, i * 72f, 0) * new Vector3(0.06f, 0, 0), Vector3.zero, new Vector3(0.055f, 0.022f, 0.05f), "flower_pink");
                    md.Add(dot, hc + new Vector3(0.02f, 0.185f, -0.02f), Vector3.zero, Vector3.one * 0.025f, "flower_yellow", false);
                    break;
                case 1: // brown hood with golden leaf
                    md.Add(G.Blob(32, 2, 0.04f, 2.5f), hc + new Vector3(0, 0.05f, 0.04f), Vector3.zero, new Vector3(0.185f, 0.165f, 0.165f), hood);
                    Leaf(md, hc + new Vector3(0.04f, 0.15f, -0.04f), new Vector3(-20, 30, 10), 0.13f, "bee_gold", 0.8f);
                    break;
                case 2: // upside-down flower hat: plum dome, petal brim, curly stem and a cream flower
                {
                    var hat2 = hc + new Vector3(0, 0.115f, 0.02f);
                    md.Add(G.Blob(33, 3, 0.02f, 2f), hat2, new Vector3(-6, 0, 0), new Vector3(0.165f, 0.085f, 0.16f), hood);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f + 22.5f;
                        Leaf(md, hat2 + Quaternion.Euler(0, a, 0) * new Vector3(0, -0.012f, 0.13f), new Vector3(16, a, 0), 0.105f, i % 2 == 0 ? hood : "cloak_plum", 0.85f);
                    }
                    var st = G.Curve(new[] { hat2 + new Vector3(0, 0.07f, 0), hat2 + new Vector3(0, 0.11f, 0.005f), hat2 + new Vector3(0.03f, 0.13f, 0), hat2 + new Vector3(0.035f, 0.105f, 0) }, 4);
                    md.Add(G.Tube(st, G.Taper(st.Length, 0.011f, 0.007f), 6), Vector3.zero, Vector3.zero, Vector3.one, "stem");
                    var fl = hc + new Vector3(0.115f, 0.115f, -0.085f);
                    for (int i = 0; i < 5; i++) md.Add(ball, fl + Quaternion.Euler(0, 0, i * 72f) * new Vector3(0.022f, 0, 0), new Vector3(-20, 30, 0), new Vector3(0.022f, 0.022f, 0.01f), "white");
                    md.Add(dot, fl + new Vector3(0, 0, -0.008f), Vector3.zero, Vector3.one * 0.012f, "flower_yellow", false);
                    break;
                }
                case 3: // soft blue bucket hat sitting snugly on the curls, with a cream band and a little flower
                {
                    var hp = hc + new Vector3(0, 0.0f, 0.02f); var hr = new Vector3(8, 0, 0); // tipped back so the face shows
                    md.Add(G.Lathe(new[] { new Vector2(0, 0.07f), new Vector2(0.17f, 0.05f), new Vector2(0.238f, 0.042f), new Vector2(0.235f, 0.055f), new Vector2(0.186f, 0.075f), new Vector2(0.178f, 0.1f), new Vector2(0.15f, 0.17f), new Vector2(0.1f, 0.2f), new Vector2(0, 0.205f) }, 28), hp, hr, Vector3.one, hood);
                    md.Add(G.Torus(0.181f, 0.013f, 28, 5), hp + new Vector3(0, 0.087f, 0.012f), new Vector3(90 + 8, 0, 0), Vector3.one, "white", false);
                    var fl = hp + new Vector3(0.12f, 0.1f, -0.128f);
                    for (int i = 0; i < 5; i++) md.Add(ball, fl + Quaternion.Euler(0, 0, i * 72f) * new Vector3(0.02f, 0, 0), new Vector3(-10, 25, 0), new Vector3(0.02f, 0.02f, 0.009f), "flower_yellow");
                    md.Add(dot, fl + new Vector3(0, 0, -0.008f), Vector3.zero, Vector3.one * 0.011f, "white", false);
                    break;
                }
            }
            if (antennae)
                foreach (float sx in new[] { -1f, 1f })
                {
                    var ap = G.Curve(new[] { hc + new Vector3(sx * 0.05f, 0.14f, 0), hc + new Vector3(sx * 0.08f, 0.24f, -0.01f), hc + new Vector3(sx * 0.12f, 0.29f, 0) }, 3);
                    md.Add(G.Tube(ap, G.Taper(ap.Length, 0.009f, 0.007f), 5), Vector3.zero, Vector3.zero, Vector3.one, "bee_brown");
                    md.Add(ball, ap[ap.Length - 1], Vector3.zero, Vector3.one * 0.028f, "bee_gold");
                    if (hat == 3) md.Add(dot, new Vector3(sx * 0.095f, 0.34f, 0.13f), new Vector3(0, sx * 40, sx * 30), new Vector3(0.06f, 0.038f, 0.006f), "wing", false); // small wings on the back
                    else md.Add(dot, new Vector3(sx * 0.12f, 0.3f, 0.1f), new Vector3(0, sx * 30, sx * 20), new Vector3(0.1f, 0.06f, 0.01f), "wing", false); // wings
                }
            if (id == "Res_BeeGold") for (int k = 0; k < 2; k++) md.Add(G.Torus(0.14f, 0.025f, 18, 5), new Vector3(0, 0.12f + k * 0.08f, 0.01f), new Vector3(90, 0, 0), new Vector3(1.03f, 1.03f, 1f), "bee_brown");
            if (hat >= 2) // little satchel resting on the hip (flap + gold button)
            {
                md.Add(G.RoundedBox(new Vector3(0.07f, 0.065f, 0.04f), 0.016f), new Vector3(-0.14f, 0.1f, -0.03f), new Vector3(0, 70, 0), Vector3.one, "satchel");
                md.Add(G.RoundedBox(new Vector3(0.074f, 0.028f, 0.044f), 0.012f), new Vector3(-0.142f, 0.122f, -0.031f), new Vector3(0, 70, 0), Vector3.one, "boot");
                md.Add(dot, new Vector3(-0.162f, 0.112f, -0.04f), Vector3.zero, Vector3.one * 0.009f, "chest_gold", false);
            }
            foreach (float sx in new[] { -1f, 1f }) md.Add(ball, new Vector3(sx * 0.15f, 0.2f, -0.03f), new Vector3(0, 0, sx * 15), new Vector3(0.04f, 0.07f, 0.04f), "bear_tan");
            Part(body.transform, id, "Model", md, Vector3.zero);
            Feet(root.transform, id, "boot", 0.065f, 0.045f);
            Life(root, 0.01f, 2.5f, 18f, false);
            Save(root, id);
        }
    }
}
