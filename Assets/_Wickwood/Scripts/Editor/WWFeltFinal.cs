// Wickwood - final needle-felt look, tuned per material family (graphics only: no objects, layout or gameplay change).
// Bigger readable wool fibres, multi-coloured fibres, soft fuzzy halos. Called from WWVillage.CreateMaterials so a rebuild keeps it.
// Menu: Wickwood > Felt Look > Apply To Materials.
using UnityEditor;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWFeltFinal
    {
        // name, strength, fuzz(m), cutoff, scale, mottling, sheen, bump, colouredFibres
        static readonly object[][] Table =
        {
            new object[] { "M_Palette_Tree",   0.95f, 0.05f,  0.52f,  6f, 0.12f, 0.50f, 1.10f, 0.45f }, // big woolly crowns
            new object[] { "M_Palette",        0.80f, 0.014f, 0.68f, 12f, 0.10f, 0.40f, 0.85f, 0.28f }, // props & buildings
            new object[] { "M_Palette_Plant",  0.80f, 0.014f, 0.66f, 26f, 0.08f, 0.45f, 0.85f, 0.25f }, // flowers & bushes
            new object[] { "M_Palette_Animal", 0.95f, 0.026f, 0.58f, 26f, 0.06f, 0.50f, 0.90f, 0.20f }, // felt friends
            new object[] { "M_Plaster",        0.70f, 0.010f, 0.74f, 14f, 0.08f, 0.35f, 0.80f, 0.20f },
            new object[] { "M_Felt_Ground",    0.85f, 0.020f, 0.62f,  4f, 0.16f, 0.30f, 1.20f, 0.55f }, // mossy patchwork
            new object[] { "M_Terrain",        0.85f, 0.020f, 0.62f,  4f, 0.16f, 0.30f, 1.20f, 0.55f },
            new object[] { "M_Mud",            0.70f, 0f,     0.70f,  6f, 0.12f, 0.20f, 1.00f, 0.30f },
            new object[] { "M_Stone_Cobble",   0.70f, 0.010f, 0.70f, 10f, 0.10f, 0.35f, 0.90f, 0.25f }, // felt pebbles
            new object[] { "M_Stone_Ruin",     0.70f, 0.010f, 0.70f, 10f, 0.10f, 0.35f, 0.90f, 0.25f },
        };
        static readonly string[] Woods = { "M_Wood", "M_Wood_Light", "M_Wood_Dark", "M_Wood_Door" };
        static readonly string[] Roofs = { "M_Roof_Red", "M_Roof_Green", "M_Roof_Plum", "M_Roof_Blue", "M_Roof_Dome" };

        static void Set(string name, float str, float fuzz, float cut, float scale, float mot, float sheen, float bump, float hue)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(WWPaths.Mats + "/" + name + ".mat");
            if (m == null || m.shader == null || m.shader.name != "Wickwood/StylizedLit") return;
            WWMat.Felt(m, str, fuzz, cut, scale, mot, sheen);
            m.SetFloat("_FeltBump", bump); m.SetFloat("_HueJitter", hue);
            m.SetColor("_WarmTint", new Color(1f, 0.88f, 0.55f)); m.SetColor("_CoolTint", new Color(0.8f, 0.9f, 0.84f));
            m.SetColor("_RimColor", new Color(1f, 0.92f, 0.8f));
            EditorUtility.SetDirty(m);
        }

        [MenuItem("Wickwood/Felt Look/Apply To Materials")]
        public static void Apply()
        {
            foreach (var r in Table) Set((string)r[0], (float)r[1], (float)r[2], (float)r[3], (float)r[4], (float)r[5], (float)r[6], (float)r[7], (float)r[8]);
            foreach (var w in Woods) Set(w, 0.55f, 0f, 0.7f, 12f, 0.08f, 0.25f, 0.75f, 0.15f);
            foreach (var r in Roofs) Set(r, 0.90f, 0.024f, 0.6f, 9f, 0.12f, 0.45f, 1.0f, 0.32f);
            AssetDatabase.SaveAssets();
        }
    }
}
