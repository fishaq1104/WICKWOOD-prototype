// Wickwood editor toolkit - particle effect prefabs (fireflies, pollen, magic, smoke, sparkle burst).
using UnityEditor;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWVfx
    {
        static string Dir => WWPaths.Prefabs + "/VFX/";

        public static void BuildAll()
        {
            Ambient("VFX_Fireflies_Warm", "M_P_Firefly", new Vector3(40, 4, 40), 14, new Vector2(5, 9), new Vector2(0.08f, 0.16f), 0.5f, 160);
            Ambient("VFX_Fireflies_Cool", "M_P_FireflyCool", new Vector3(40, 5, 40), 16, new Vector2(5, 9), new Vector2(0.08f, 0.17f), 0.5f, 180);
            Ambient("VFX_Pollen", "M_P_Pollen", new Vector3(70, 6, 70), 30, new Vector2(8, 12), new Vector2(0.03f, 0.06f), 0.25f, 400);
            Magic();
            Smoke();
            Burst();
            AssetDatabase.SaveAssets();
        }

        static ParticleSystem Create(string name, string mat, out GameObject go)
        {
            go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = WWMat.Get(mat);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = true;
            return ps;
        }

        static Gradient Fade(Color c, float inT = 0.2f, float outT = 0.75f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, inT), new GradientAlphaKey(1, outT), new GradientAlphaKey(0, 1) });
            return g;
        }

        static void Ambient(string name, string mat, Vector3 box, float rate, Vector2 life, Vector2 size, float noise, int max)
        {
            var ps = Create(name, mat, out var go);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.maxParticles = max;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
            main.gravityModifier = -0.004f;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; sh.position = new Vector3(0, box.y * 0.5f, 0);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Fade(Color.white));
            var nz = ps.noise; nz.enabled = true; nz.strength = noise; nz.frequency = 0.3f; nz.scrollSpeed = 0.2f; nz.quality = ParticleSystemNoiseQuality.Medium;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(0.3f, 1.1f), new Keyframe(0.55f, 0.75f), new Keyframe(0.8f, 1.1f), new Keyframe(1, 0.5f)));
            WWAssets.SavePrefab(go, Dir + name + ".prefab");
        }

        static void Magic()
        {
            var ps = Create("VFX_Magic", "M_P_Magic", out var go);
            var main = ps.main; main.loop = true; main.prewarm = true; main.maxParticles = 200;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.gravityModifier = -0.03f;
            var em = ps.emission; em.rateOverTime = 18;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.1f; sh.rotation = new Vector3(-90, 0, 0); sh.radiusThickness = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.85f, 0.7f, 1f), 0), new GradientColorKey(new Color(1f, 0.85f, 0.6f), 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.4f; nz.frequency = 0.6f;
            WWAssets.SavePrefab(go, Dir + "VFX_Magic.prefab");
        }

        static void Smoke()
        {
            var ps = Create("VFX_ChimneySmoke", "M_P_Smoke", out var go);
            var main = ps.main; main.loop = true; main.prewarm = true; main.maxParticles = 40;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var em = ps.emission; em.rateOverTime = 4;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8; sh.radius = 0.12f; sh.rotation = new Vector3(-90, 0, 0);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.85f, 0.85f, 0.9f), 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 3f));
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.25f; nz.frequency = 0.4f;
            WWAssets.SavePrefab(go, Dir + "VFX_ChimneySmoke.prefab");
        }

        static void Burst()
        {
            var ps = Create("VFX_SparkleBurst", "M_P_Sparkle", out var go);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.maxParticles = 60; main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.gravityModifier = 0.4f;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 40) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Fade(Color.white, 0.05f, 0.6f));
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            WWAssets.SavePrefab(go, Dir + "VFX_SparkleBurst.prefab");
        }
    }
}
