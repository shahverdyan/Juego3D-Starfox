using System.IO;
using UnityEditor;
using UnityEngine;
using static BuilderKit;

// Builds the big explosions: the pilot's bomb and the Warden's meltdown. Low-poly shapes (BlastShape) that grow and
// fade plus a spray of particles on the root, which also removes the whole effect when it ends.
public static class BlastBuilder
{
    const string MaterialFolder = "Assets/Materials/Effects";
    const string ShaderFolder = "Assets/OrbitalEncounters/Effects/";
    const string PulseWavePath = "Assets/Prefabs/Combat/PulseWave.prefab"; // A's old bomb effect: spray and sound
    public const string BombPath = "Assets/Prefabs/Combat/PulseBomb.prefab";
    public const string BombBlastPath = "Assets/Prefabs/Combat/BombBlast.prefab";
    public const string ArmBlastPath = "Assets/Prefabs/Boss/WardenArmBlast.prefab";
    public const string OverloadPath = "Assets/Prefabs/Boss/WardenOverload.prefab";
    public const string MeltdownPath = "Assets/Prefabs/Boss/WardenMeltdown.prefab";
    public static readonly string[] Generated = { BombBlastPath, ArmBlastPath, OverloadPath, MeltdownPath };

    const float DyingTime = 2f; // BossController.dyingTime
    const int Layer = Layers.Default;

    [MenuItem("Tools/Brecha/Build explosions")]
    static void BuildFromMenu() => BuildAll(Asset<Material>("Assets/Materials/Boss/BossCore.mat"));

    public static void BuildAll(Material core)
    {
        Directory.CreateDirectory(MaterialFolder);
        Directory.CreateDirectory("Assets/Prefabs/Boss");

        Material fire = Fire("MeltdownFire", new Color(4f, 2f, 0.6f), new Color(2.2f, 0.2f, 0.015f), new Color(0.12f, 0.05f, 0.06f));
        Material plasma = Fire("BombPlasma", new Color(3.2f, 2.2f, 4f), new Color(0.75f, 0.09f, 2.4f), new Color(0.2f, 0.04f, 0.6f));
        Material flash = Shock("MeltdownFlash", new Color(5f, 3.2f, 1.6f), -2.5f, 0f, false);
        Material heat = Shock("MeltdownShock", new Color(2f, 0.5f, 0.1f), 2.6f, 0.02f, false);
        Material heatRing = Shock("MeltdownRing", new Color(1.6f, 0.5f, 0.12f), 0f, 0f, false);
        Material gather = Shock("MeltdownGather", new Color(1.8f, 0.4f, 0.07f), 2f, 0.05f, true);
        Material bombFlash = Shock("BombFlash", new Color(3f, 2f, 4.5f), -2.5f, 0f, false);
        Material bombShell = Shock("BombShell", new Color(0.95f, 0.3f, 2.4f), 2f, 0.05f, false);
        Material bombRing = Shock("BombRing", new Color(0.9f, 0.4f, 2f), 0f, 0f, false);

        BuildBomb(plasma, bombFlash, bombShell, bombRing);
        BuildArmBlast(fire, flash);
        BuildOverload(core, gather);
        BuildMeltdown(fire, flash, heat, heatRing);
        AssetDatabase.SaveAssets();
    }

    // ---------- Materials ----------

    static Material Effect(string name, string shader)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Asset<Shader>(ShaderFolder + shader + ".shader"));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Material Fire(string name, Color hot, Color fire, Color smoke)
    {
        Material material = Effect(name, "Fireball");
        material.SetColor("_Hot", hot);
        material.SetColor("_Fire", fire);
        material.SetColor("_Smoke", smoke);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material Shock(string name, Color light, float rim, float fill, bool gather)
    {
        Material material = Effect(name, "Shock");
        material.SetColor("_Color", light);
        material.SetFloat("_Rim", rim);
        material.SetFloat("_Fill", fill);
        material.SetFloat("_Gather", gather ? 1f : 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------- Pieces ----------

    static BlastShape Shape(GameObject root, string mesh, string name, Material material, Vector3 at, Vector3 euler,
        float delay, float duration, float from, float to, float spin = 0f)
    {
        Renderer part = Model(EncounterModels + mesh + ".fbx", name, root.transform, at, euler, Vector3.one * Mathf.Max(0.01f, from), material, Layer);
        var shape = Get<BlastShape>(part.gameObject);
        Set(shape, ("delay", delay), ("duration", duration), ("from", from), ("to", to), ("spin", new Vector3(0f, spin, 0f)));
        return shape;
    }

    static void Piece(GameObject root, string mesh, string name, Vector3 at, Vector3 euler, float scale, Vector3 velocity, Vector3 spin, float life)
    {
        Renderer part = Model(EncounterModels + mesh + ".fbx", name, root.transform, at, euler, Vector3.one * scale, Asset<Material>(HullMaterialPath), Layer);
        Set(Get<Wreckage>(part.gameObject), ("velocity", velocity), ("spin", spin), ("life", life));
    }

    // The root's own particles. Its duration covers every shape: when it stops, the effect destroys itself.
    static void Spray(GameObject root, Color tint, int count, float life, float speed, float size, float total)
    {
        root.layer = Layer;
        var main = root.GetComponent<ParticleSystem>().main;
        main.duration = total;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
        main.startColor = tint;
        root.GetComponent<ParticleSystem>().emission.SetBurst(0, new ParticleSystem.Burst(0f, (short)count));
    }

    static void SaveFrom(string source, string path, System.Action<GameObject> build)
    {
        if (!File.Exists(path)) AssetDatabase.CopyAsset(source, path);
        Save(path, build);
    }

    static void Mute(GameObject root)
    {
        foreach (AudioSource voice in root.GetComponents<AudioSource>()) Object.DestroyImmediate(voice);
    }

    // ---------- Bomb ----------

    // The shell stops exactly where the damage does. Over in 0.75 s and see-through, so shots stay visible behind it.
    static void BuildBomb(Material plasma, Material flash, Material shell, Material ring)
    {
        var bomb = Asset<GameObject>(BombPath).GetComponent<Bomb>();
        float radius = new SerializedObject(bomb).FindProperty("blastRadius").floatValue;
        SaveFrom(PulseWavePath, BombBlastPath, root =>
        {
            Spray(root, Color.white, 90, 0.6f, radius / 0.6f, 0.16f, 0.8f); // Bomb sets the speed from its own radius
            Shape(root, "BlastShell", "Flash", flash, Vector3.zero, Vector3.zero, 0f, 0.16f, 0.6f, 2.6f);
            Shape(root, "BlastFire", "Plasma", plasma, Vector3.zero, Vector3.zero, 0f, 0.4f, 0.3f, 1.35f, 160f);
            Shape(root, "BlastShell", "Shell", shell, Vector3.zero, Vector3.zero, 0f, 0.75f, 0.4f, radius, 50f);
            Shape(root, "BlastRing", "Ring", ring, Vector3.zero, new Vector3(72f, 0f, 14f), 0.04f, 0.55f, 0.6f, radius, 60f);
        });
        var effect = Asset<GameObject>(BombBlastPath).GetComponent<ParticleSystem>();
        if (Linked(bomb, "blastEffect") == effect) return; // leave A's prefab alone once it is linked
        Set(bomb, ("blastEffect", effect));
        EditorUtility.SetDirty(bomb);
        PrefabUtility.SavePrefabAsset(bomb.gameObject);
    }

    static Object Linked(Object target, string field) => new SerializedObject(target).FindProperty(field).objectReferenceValue;

    // ---------- Warden ----------

    static void BuildArmBlast(Material fire, Material flash) => SaveFrom(TargetBreakPath, ArmBlastPath, root =>
    {
        Mute(root); // BossController plays the sound
        Spray(root, Hex("#FF8A3A"), 26, 0.6f, 5f, 0.2f, 0.8f);
        Shape(root, "BlastShell", "Flash", flash, Vector3.zero, Vector3.zero, 0f, 0.12f, 0.5f, 1.8f);
        Shape(root, "BlastFire", "Fire", fire, Vector3.zero, new Vector3(20f, 50f, 0f), 0f, 0.7f, 0.3f, 1.5f, 120f);
        Shape(root, "BlastFire", "Fire2", fire, new Vector3(0.6f, 0.4f, -0.3f), new Vector3(70f, 0f, 30f), 0.08f, 0.6f, 0.1f, 0.85f, -160f);
    });

    // Stands in for the destroyed core: swells and flickers, then the light outside falls into it.
    static void BuildOverload(Material core, Material gather) => Save(OverloadPath, root =>
    {
        root.layer = Layer;
        float collapse = BossPattern.Collapse * DyingTime;
        BlastShape swell = Shape(root, "WardenCore", "Core", core, Vector3.zero, Vector3.zero, 0f, collapse, 1f, 1.35f, 90f);
        Set(swell, ("flicker", 9f));
        BlastShape shrink = Shape(root, "WardenCore", "CoreShrink", core, Vector3.zero, Vector3.zero, collapse, DyingTime - collapse, 1.35f, 0.25f, 400f);
        Set(shrink, ("rush", true));
        BlastShape fall = Shape(root, "BlastShell", "Gather", gather, Vector3.zero, Vector3.zero, collapse - 0.1f, DyingTime - collapse + 0.1f, 7f, 0.4f);
        Set(fall, ("rush", true));
    });

    static void BuildMeltdown(Material fire, Material flash, Material shock, Material ring) => SaveFrom(TargetBreakPath, MeltdownPath, root =>
    {
        Mute(root);
        Spray(root, Hex("#FF7A2A"), 130, 1.9f, 12f, 0.36f, 2f);
        Shape(root, "BlastShell", "Flash", flash, Vector3.zero, Vector3.zero, 0f, 0.26f, 3f, 12f);
        Shape(root, "BlastFire", "Fire", fire, Vector3.zero, new Vector3(15f, 0f, 0f), 0f, 1.5f, 1f, 6.2f, 35f);
        Shape(root, "BlastFire", "FireRight", fire, new Vector3(3f, 1.9f, -1.2f), new Vector3(0f, 70f, 20f), 0.12f, 1.2f, 0.2f, 2.9f, -60f);
        Shape(root, "BlastFire", "FireLeft", fire, new Vector3(-3.3f, -1.4f, -0.8f), new Vector3(60f, 10f, 0f), 0.24f, 1.2f, 0.2f, 2.6f, 70f);
        Shape(root, "BlastFire", "FireTop", fire, new Vector3(-1.4f, 3.2f, 0.4f), new Vector3(0f, 130f, 50f), 0.36f, 1.1f, 0.2f, 2.1f, -80f);
        Shape(root, "BlastShell", "Shock", shock, Vector3.zero, Vector3.zero, 0.02f, 0.7f, 2f, 12f);
        // Nearly level, so it sweeps past the ship as a disc.
        Shape(root, "BlastRing", "Ring", ring, Vector3.zero, new Vector3(76f, 0f, 10f), 0.04f, 1f, 1.5f, 20f, 20f);
        Shape(root, "BlastRing", "RingFront", ring, Vector3.zero, new Vector3(10f, 24f, 0f), 0.14f, 0.8f, 1f, 11f, -30f);

        // The back shell breaks in four; ribs and plating fly past the camera, clear of the middle of the screen.
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, 90f * i);
            Vector3 away = turn * new Vector3(-0.707f, 0.707f, 0f);
            Piece(root, "WreckShell", $"Shell{i}", away * 1.9f + Vector3.forward * 1.4f, new Vector3(0f, 0f, 90f * i), 1f,
                away * (4.2f + i * 0.5f) + Vector3.back * (3f + i * 2f), new Vector3(60f + 25f * i, -80f + 45f * i, 50f), 1.9f);
        }
        for (int i = 0; i < 10; i++)
        {
            float angle = i * 36f + 11f;
            Vector3 away = Quaternion.Euler(0f, 0f, angle) * Vector3.up;
            Piece(root, i % 2 == 0 ? "WreckRib" : "WreckPlate", $"Chip{i}", away * 1.4f, new Vector3(i * 47f, i * 71f, angle), 0.75f + 0.12f * (i % 3),
                away * (6f + i % 4) + Vector3.back * (6f + i * 7 % 10 * 2f), new Vector3(170f - 40f * i, 130f, 90f + 20f * i), 1.8f);
        }
    });
}
