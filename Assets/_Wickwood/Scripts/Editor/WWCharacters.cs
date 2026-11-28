// Wickwood - the cast, built from the character design sheets as soft needle-felted figures.
// Every character faces -Z, pivot at the feet. Moving parts are children named Body/Head/Tail/EarL/EarR/FootL/FootR.
// Menu: Wickwood > Characters > Build All  |  Build Lineup Scene (preview scene, not in the build).
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using G = Wickwood.EditorTools.WWMeshGen;

namespace Wickwood.EditorTools
{
    public static partial class WWCharacters
    {
        static string M => WWPaths.Models + "/Characters";
        static string P => WWPaths.Prefabs + "/Characters/";
        static Material Felt => WWMat.Get("M_Palette_Animal");
        static Mesh dot, ball, ballHi, leafMesh;

        static void Init()
        {
            WWPaths.Ensure(M); WWPaths.Ensure(WWPaths.Prefabs + "/Characters");
            dot = G.Icosphere(1); ball = G.Blob(5, 2, 0.025f, 2f); ballHi = G.Blob(5, 3, 0.025f, 2f); leafMesh = G.Blob(11, 1, 0.04f, 2f);
        }

        static WWModel New() => new WWModel { palette = Felt };

        static GameObject Part(Transform parent, string id, string name, WWModel md, Vector3 pos)
        {
            var go = md.Build(id + "_" + name, M);
            go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            return go;
        }

        static GameObject Empty(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; return go;
        }

        /// Big glossy storybook eyes, highlights, blush and a small smile. c = face centre, r = face radius (x), z = front surface.
        static void Face(WWModel md, Vector3 c, float r, float frontZ, float eye = 1f, string mouth = "smile")
        {
            float ex = r * 0.38f, ey = c.y + r * 0.02f;
            foreach (float sx in new[] { -1f, 1f })
            {
                md.Add(dot, new Vector3(c.x + sx * ex, ey, frontZ + 0.006f), Vector3.zero, new Vector3(0.21f, 0.27f, 0.1f) * r * eye, "ink", false);
                md.Add(dot, new Vector3(c.x + sx * ex + r * 0.06f, ey + r * 0.09f, frontZ - 0.012f * r / 0.25f), Vector3.zero, Vector3.one * r * 0.075f * eye, "white", false);
                md.Add(dot, new Vector3(c.x + sx * ex - r * 0.05f, ey - r * 0.07f, frontZ - 0.008f * r / 0.25f), Vector3.zero, Vector3.one * r * 0.035f * eye, "white", false);
                md.Add(dot, new Vector3(c.x + sx * r * 0.66f, ey - r * 0.26f, frontZ + 0.04f * r), Vector3.zero, new Vector3(0.16f, 0.09f, 0.05f) * r, "cheek", false);
            }
            if (mouth == "smile")
                md.Add(G.Torus(r * 0.11f, r * 0.022f, 14, 5, 180f), new Vector3(c.x, ey - r * 0.27f, frontZ + 0.02f * r), new Vector3(0, 0, 180), Vector3.one, "ink", false);
            else if (mouth == "worried")
                md.Add(G.Torus(r * 0.09f, r * 0.02f, 14, 5, 180f), new Vector3(c.x, ey - r * 0.36f, frontZ + 0.02f * r), Vector3.zero, Vector3.one, "ink", false);
        }

        static void Leaf(WWModel md, Vector3 pos, Vector3 euler, float len, string col, float width = 0.55f)
        {
            md.Add(leafMesh, pos, euler, new Vector3(len * width, len * 0.12f, len), col);
        }

        static GameObject Save(GameObject root, string file)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return WWAssets.SavePrefab(root, P + file + ".prefab");
        }

        // ================================================================ THE MENDER (player, ~1.15 m)
        public static void Mender()
        {
            Init();
            const string id = "Mender";
            var root = new GameObject("Hero_Placeholder"); // keeps the player prefab's identity (same file, same part names)
            var body = Empty(root.transform, "Body", Vector3.zero);

            var torso = New();
            // cream tunic belly, peeking out of the open leaf cloak
            torso.Add(G.Lathe(new[] { new Vector2(0, 0.1f), new Vector2(0.17f, 0.1f), new Vector2(0.22f, 0.2f), new Vector2(0.22f, 0.38f), new Vector2(0.17f, 0.52f), new Vector2(0.09f, 0.6f), new Vector2(0, 0.62f) }, 20),
                      new Vector3(0, 0, -0.035f), Vector3.zero, Vector3.one, "tunic_cream");
            // leaf cloak: a cape over the shoulders and back, scalloped leaf hem
            torso.Add(G.Lathe(new[] { new Vector2(0, 0.66f), new Vector2(0.14f, 0.64f), new Vector2(0.22f, 0.55f), new Vector2(0.27f, 0.36f), new Vector2(0.3f, 0.2f), new Vector2(0.3f, 0.17f), new Vector2(0, 0.17f) }, 22),
                      new Vector3(0, 0, 0.05f), Vector3.zero, new Vector3(1f, 1f, 0.92f), "cloak_leaf");
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.Lerp(-150f, 150f, i / 10f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a) * 0.285f, 0.2f, 0.05f + Mathf.Cos(a) * 0.26f);
                Leaf(torso, p + new Vector3(0, -0.02f, 0), new Vector3(72f, a * Mathf.Rad2Deg, 0), 0.12f, i % 2 == 0 ? "cloak_leaf2" : "cloak_leaf", 0.75f);
            }
            // crossed satchel straps + satchel
            torso.Add(G.Torus(0.235f, 0.014f, 24, 5), new Vector3(0, 0.38f, 0.0f), new Vector3(0, 0, 38), new Vector3(1f, 1f, 1.15f), "satchel", false);
            torso.Add(G.Torus(0.235f, 0.014f, 24, 5), new Vector3(0, 0.38f, 0.0f), new Vector3(0, 0, -38), new Vector3(1f, 1f, 1.15f), "satchel", false);
            torso.Add(G.RoundedBox(new Vector3(0.16f, 0.13f, 0.07f), 0.025f), new Vector3(0.2f, 0.25f, -0.13f), new Vector3(0, -30, 0), Vector3.one, "satchel");
            torso.Add(G.RoundedBox(new Vector3(0.165f, 0.06f, 0.075f), 0.02f), new Vector3(0.2f, 0.3f, -0.135f), new Vector3(0, -30, 0), Vector3.one, "boot");
            torso.Add(dot, new Vector3(0.215f, 0.28f, -0.18f), Vector3.zero, Vector3.one * 0.016f, "chest_gold", false);
            // little arms (leaf sleeves) with hands
            foreach (float sx in new[] { -1f, 1f })
            {
                torso.Add(ball, new Vector3(sx * 0.24f, 0.42f, -0.02f), new Vector3(0, 0, sx * 20), new Vector3(0.075f, 0.14f, 0.075f), "cloak_leaf2");
                torso.Add(ball, new Vector3(sx * 0.27f, 0.29f, -0.05f), Vector3.zero, Vector3.one * 0.05f, "mender_skin");
            }
            Part(body.transform, id, "Torso", torso, Vector3.zero);

            // head: face, brown hair, leaf hood framing the face
            var head = New();
            head.Add(ballHi, Vector3.zero, Vector3.zero, new Vector3(0.27f, 0.25f, 0.25f), "mender_skin");
            head.Add(G.Blob(7, 3, 0.05f, 2.4f), new Vector3(0, 0.05f, 0.035f), Vector3.zero, new Vector3(0.285f, 0.245f, 0.265f), "hair_brown");
            for (int i = -2; i <= 2; i++) // fringe tufts
                head.Add(ball, new Vector3(i * 0.065f, 0.15f - Mathf.Abs(i) * 0.02f, -0.195f + Mathf.Abs(i) * 0.02f), new Vector3(20, 0, i * 12), new Vector3(0.065f, 0.06f, 0.05f), "hair_brown");
            head.Add(G.Blob(8, 3, 0.03f, 2f), new Vector3(0, 0.05f, 0.1f), Vector3.zero, new Vector3(0.345f, 0.33f, 0.31f), "cloak_leaf");
            head.Add(G.Torus(0.27f, 0.035f, 28, 6), new Vector3(0, 0.02f, -0.16f), new Vector3(0, 0, 0), new Vector3(1f, 1.02f, 1f), "cloak_leaf2"); // hood rim
            head.Add(G.Cone(0.12f, 0.12f, 12), new Vector3(0, 0.33f, 0.12f), new Vector3(-20, 0, 0), Vector3.one, "cloak_leaf");                 // hood point
            Face(head, new Vector3(0, -0.035f, 0), 0.25f, -0.235f, 1.05f);
            var headGo = Part(body.transform, id, "Head", head, new Vector3(0, 0.84f, 0));

            // sprout on the hood: sways like a tail
            var sprout = New();
            var sp = G.Curve(new[] { Vector3.zero, new Vector3(0, 0.06f, 0.01f), new Vector3(0.01f, 0.11f, 0f) }, 3);
            sprout.Add(G.Tube(sp, G.Taper(sp.Length, 0.016f, 0.012f), 6), Vector3.zero, Vector3.zero, Vector3.one, "stem");
            Leaf(sprout, new Vector3(-0.07f, 0.13f, 0), new Vector3(0, 0, 22), 0.15f, "cloak_leaf2", 0.6f);
            Leaf(sprout, new Vector3(0.07f, 0.13f, 0), new Vector3(0, 0, -22), 0.15f, "cloak_leaf2", 0.6f);
            Part(headGo.transform, id, "Tail", sprout, new Vector3(0, 0.38f, 0.08f));
            // round hood ears
            foreach (float sx in new[] { -1f, 1f })
            {
                var ear = New();
                ear.Add(ball, Vector3.zero, Vector3.zero, new Vector3(0.05f, 0.08f, 0.07f), "hair_brown");
                ear.Add(ball, new Vector3(sx * -0.012f, 0, -0.01f), Vector3.zero, new Vector3(0.035f, 0.055f, 0.045f), "satchel");
                Part(headGo.transform, id, sx < 0 ? "EarL" : "EarR", ear, new Vector3(sx * 0.33f, 0.02f, 0.06f));
            }
            // boots (outside Body so they don't squash)
            foreach (float sx in new[] { -1f, 1f })
            {
                var foot = New();
                foot.Add(ball, Vector3.zero, Vector3.zero, new Vector3(0.085f, 0.075f, 0.115f), "boot");
                foot.Add(G.Torus(0.07f, 0.014f, 14, 4), new Vector3(0, 0.055f, 0.01f), new Vector3(90, 0, 0), Vector3.one, "satchel", false);
                Part(root.transform, id, sx < 0 ? "FootL" : "FootR", foot, new Vector3(sx * 0.1f, 0.07f, -0.02f));
            }
            Save(root, "Hero_Placeholder");
        }

        // ================================================================ WICK, the lantern guide (~0.55 m, floats)
        public static void Wick()
        {
            Init();
            const string id = "Wick";
            var glass = WWMat.MakeS("M_Wick_Glass", new Color(1f, 0.62f, 0.2f), null, null, 0f, new Color(0.9f, 0.42f, 0.08f) * 0.55f, 0.35f, 0.3f);
            WWMat.Felt(glass, 0.25f, 0f, 0.7f, 20f, 0.04f, 0.4f);
            var root = new GameObject("Wick");
            var body = Empty(root.transform, "Body", new Vector3(0, 0.35f, 0)); // floats above the ground

            var md = New();
            md.AddMat(G.Blob(3, 3, 0.01f, 2f), new Vector3(0, 0.28f, 0), Vector3.zero, new Vector3(0.24f, 0.25f, 0.24f), glass);
            for (int i = 0; i < 6; i++) // metal ribs
                md.Add(G.Torus(0.25f, 0.012f, 28, 5), new Vector3(0, 0.28f, 0), new Vector3(0, i * 30f + 15f, 0), new Vector3(1f, 1.04f, 1f), "metal_beige", false);
            md.Add(G.Lathe(new[] { new Vector2(0, 0.6f), new Vector2(0.07f, 0.6f), new Vector2(0.15f, 0.55f), new Vector2(0.19f, 0.5f), new Vector2(0.17f, 0.47f), new Vector2(0, 0.47f) }, 22), Vector3.zero, Vector3.zero, Vector3.one, "metal_beige");
            md.Add(G.Lathe(new[] { new Vector2(0, 0.09f), new Vector2(0.17f, 0.09f), new Vector2(0.16f, 0.04f), new Vector2(0.11f, 0f), new Vector2(0, 0f) }, 22), Vector3.zero, Vector3.zero, Vector3.one, "metal_beige");
            md.Add(G.Torus(0.045f, 0.013f, 16, 5), new Vector3(-0.035f, 0.66f, 0), Vector3.zero, Vector3.one, "metal_beige", false); // curly handle
            md.Add(G.Torus(0.045f, 0.013f, 16, 5), new Vector3(0.035f, 0.66f, 0), Vector3.zero, Vector3.one, "metal_beige", false);
            Face(md, new Vector3(0, 0.27f, 0), 0.24f, -0.238f, 1.15f);
            Part(body.transform, id, "Lantern", md, Vector3.zero);

            var light = Empty(body.transform, "Glow", new Vector3(0, 0.28f, 0)).AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.74f, 0.42f); light.intensity = 1.3f; light.range = 4.5f; light.shadows = LightShadows.None;
            var pulse = light.gameObject.AddComponent<Wickwood.WWPulse>(); pulse.targetLight = light; pulse.lightMin = 1.0f; pulse.lightMax = 1.6f; pulse.speed = 0.9f;
            var fb = root.AddComponent<Wickwood.WWFloatBob>(); fb.bobHeight = 0.08f; fb.bobSpeed = 1.5f; fb.swayDegrees = 5f; fb.breathe = 0.015f; fb.lookDegrees = 25f;
            var sc = root.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.center = new Vector3(0, 0.63f, 0); sc.radius = 0.6f;
            Save(root, "Wick");
        }

        // ================================================================ build + preview
        [MenuItem("Wickwood/Characters/Build All")]
        public static void BuildAll()
        {
            WWPalette.BuildTexture();
            Mender(); Wick();
            BuildMore();
            AssetDatabase.SaveAssets();
        }
        static partial void BuildMoreImpl();
        static void BuildMore() { BuildMoreImpl(); }

        public const string LineupScene = "Assets/_Wickwood/Scenes/Character_Lineup.unity";
        public static readonly string[] Lineup = { "Hero_Placeholder", "Wick" , "Bramble", "Fen", "Pip", "Rook", "Res_Gardener", "Res_BeeGold", "Res_PathPlum", "Res_BeeBlue" };

        [MenuItem("Wickwood/Characters/Build Lineup Scene")]
        public static string BuildLineup()
        {
            if (File.Exists(LineupScene)) AssetDatabase.DeleteAsset(LineupScene);
            AssetDatabase.CopyAsset("Assets/_Wickwood/Scenes/MainMenu.unity", LineupScene);
            var scene = EditorSceneManager.OpenScene(LineupScene);
            var canvas = GameObject.Find("Menu_Canvas"); if (canvas) canvas.SetActive(false);
            var cam = Camera.main; var orbit = cam ? cam.GetComponent<Wickwood.WWMenuCamera>() : null; if (orbit) orbit.enabled = false;
            var row = new GameObject("Character_Lineup");
            int n = 0; float x0 = -4.05f;
            foreach (var name in Lineup)
            {
                var pf = WWAssets.LoadPrefab("Characters/" + name); if (pf == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, row.transform);
                go.transform.position = new Vector3(x0 + n * 0.9f, 0.01f, -8.6f); go.transform.rotation = Quaternion.identity; n++;
            }
            EditorSceneManager.SaveScene(scene);
            return "lineup: " + n + " characters";
        }
    }
}
