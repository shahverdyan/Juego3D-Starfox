using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using static BuilderKit;

// Builds the phase 3B content from primitives through the Editor API (no hand-edited YAML): pickups, gates,
// hazard pillars, the checkpoint arch, the four level-block templates and the LabBlocks test scene.
public static class Phase3BBuilder
{
    public const string PickupFolder = "Assets/Prefabs/Pickups";
    public const string LevelFolder = "Assets/Prefabs/Level";
    public const string MaterialFolder = "Assets/Materials/Level";
    public const string SupplyRingPath = PickupFolder + "/SupplyRing.prefab";
    public const string LaserUpgradePath = PickupFolder + "/LaserUpgrade.prefab";
    public const string BombCellPath = PickupFolder + "/BombCell.prefab";
    public const string ShieldBurstPath = PickupFolder + "/SupplyRingBurst.prefab";
    public const string LaserBurstPath = PickupFolder + "/LaserUpgradeBurst.prefab";
    public const string BombBurstPath = PickupFolder + "/BombCellBurst.prefab";
    public const string GateHighPath = LevelFolder + "/GateHigh.prefab";
    public const string GateLowPath = LevelFolder + "/GateLow.prefab";
    public const string HazardPillarPath = LevelFolder + "/HazardPillar.prefab";
    public const string CheckpointArchPath = LevelFolder + "/CheckpointArch.prefab";

    public static readonly string[] GeneratedPrefabs =
    {
        SupplyRingPath, LaserUpgradePath, BombCellPath, ShieldBurstPath, LaserBurstPath, BombBurstPath,
        GateHighPath, GateLowPath, HazardPillarPath, CheckpointArchPath,
    };

    const string SparkMaterialPath = "Assets/Materials/IonSpark.mat";
    const int DefaultLayer = 0, HazardLayer = 7, PickupLayer = 10;

    struct Palette { public Material graphite, ivory, green, cyan, violet, stripe, arch; }

    [MenuItem("Tools/Brecha/Build Phase-3B")]
    static void BuildFromMenu() => BuildAll(true);

    public static void BuildAllBatch()
    {
        try
        {
            BuildAll(false);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildAll(bool askBeforeOverwrite)
    {
        if (askBeforeOverwrite && GeneratedPrefabs.Any(File.Exists) && !EditorUtility.DisplayDialog("Brecha · Fase 3B",
                "Se reconstruirán premios, compuertas, columnas, arco y bloques (se perderán sus ajustes manuales). " +
                "SampleScene no se modifica.", "Reconstruir", "Cancelar"))
            return;
        if (askBeforeOverwrite && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(PickupFolder);
        Directory.CreateDirectory(LevelFolder);
        Directory.CreateDirectory(MaterialFolder);
        LevelSounds.WriteAll(LevelSounds.Folder); // deterministic bytes
        AssetDatabase.Refresh();

        Palette p = BuildMaterials();
        // Bursts are saved first: Save() must never nest, it tracks one prefab's children at a time.
        ParticleSystem shieldBurst = Burst(ShieldBurstPath, p.green);
        ParticleSystem laserBurst = Burst(LaserBurstPath, p.cyan);
        ParticleSystem bombBurst = Burst(BombBurstPath, p.violet);
        Save(SupplyRingPath, root => BuildPickup(root, Pickup.Kind.Shield, shieldBurst, BuildRingVisual(root, p)));
        Save(LaserUpgradePath, root => BuildPickup(root, Pickup.Kind.Laser, laserBurst, BuildLaserVisual(root, p)));
        Save(BombCellPath, root => BuildPickup(root, Pickup.Kind.Bomb, bombBurst, BuildBombVisual(root, p)));
        Save(GateHighPath, root => BuildGate(root, p, 1.2f));
        Save(GateLowPath, root => BuildGate(root, p, -1.2f));
        Save(HazardPillarPath, root => BuildPillar(root, p));
        Save(CheckpointArchPath, root => BuildArch(root, p));
        AssetDatabase.SaveAssets();
    }

    // ---------- Materials ----------

    static Palette BuildMaterials()
    {
        Material M(string name, string hex, float metal, float smooth, float glow) =>
            Material(MaterialFolder, name, Hex(hex), metal, smooth, Hex(hex) * glow);
        return new Palette
        {
            graphite = Material(MaterialFolder, "LevelGraphite", Hex("#2B2F36"), 0.6f, 0.55f, Color.black),
            ivory = Material(MaterialFolder, "LevelIvory", Hex("#E8E2D0"), 0.1f, 0.4f, Color.black),
            green = M("PickupGreen", "#3DFF8A", 0f, 0.5f, 3f),
            cyan = M("PickupCyan", "#38E8FF", 0f, 0.5f, 3f),
            violet = M("PickupViolet", "#A86BFF", 0f, 0.5f, 3f),
            stripe = M("StripeYellow", "#F2C230", 0.1f, 0.4f, 0.4f),
            arch = M("ArchCyan", "#38E8FF", 0f, 0.6f, 0.4f),
        };
    }

    // ---------- Pickups ----------

    static ParticleSystem Burst(string path, Material tint) => Save(path, root =>
    {
        BuildBurst(root);
        var main = root.GetComponent<ParticleSystem>().main;
        main.startColor = tint.GetColor("_BaseColor");
    }).GetComponent<ParticleSystem>();

    static void BuildBurst(GameObject root)
    {
        root.layer = DefaultLayer;
        var ps = Get<ParticleSystem>(root);
        var main = ps.main;
        main.duration = 0.7f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = Get<ParticleSystemRenderer>(root);
        renderer.sharedMaterial = Asset<Material>(SparkMaterialPath);
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    static void BuildPickup(GameObject root, Pickup.Kind kind, ParticleSystem burst, Transform visual)
    {
        root.layer = PickupLayer;
        foreach (Collider c in root.GetComponents<Collider>()) if (!(c is SphereCollider)) Object.DestroyImmediate(c);
        var sphere = Get<SphereCollider>(root);
        sphere.isTrigger = true;
        sphere.radius = 0.9f;
        sphere.center = Vector3.zero;
        var body = Get<Rigidbody>(root);
        body.isKinematic = true;
        body.useGravity = false;

        Set(Get<Pickup>(root), ("kind", kind), ("amount", 30), ("visual", visual), ("burst", burst),
            ("collectClip", Asset<AudioClip>(LevelSounds.CollectPath)),
            ("noEffectClip", Asset<AudioClip>(LevelSounds.NoEffectPath)));
    }

    static Transform Visual(GameObject root) => Node("Visual", root.transform, Vector3.zero, PickupLayer).transform;

    static Renderer Piece(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler,
        Material m, int layer = PickupLayer) => Part(type, name, parent, pos, scale, euler, m, layer);

    // Ring of eight green bars around a "+" sign.
    static Transform BuildRingVisual(GameObject root, Palette p)
    {
        Transform v = Visual(root);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f;
            Vector3 at = Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.6f, 0f);
            Piece(PrimitiveType.Cube, $"Bar{i}", v, at, new Vector3(0.42f, 0.1f, 0.1f), new Vector3(0f, 0f, a), p.green);
        }
        Piece(PrimitiveType.Cube, "PlusH", v, Vector3.zero, new Vector3(0.4f, 0.12f, 0.12f), Vector3.zero, p.ivory);
        Piece(PrimitiveType.Cube, "PlusV", v, Vector3.zero, new Vector3(0.12f, 0.4f, 0.12f), Vector3.zero, p.ivory);
        return v;
    }

    // Ivory rhombus frame with two cyan chevrons inside.
    static Transform BuildLaserVisual(GameObject root, Palette p)
    {
        Transform v = Visual(root);
        Piece(PrimitiveType.Cube, "Rhombus", v, Vector3.zero, new Vector3(0.75f, 0.75f, 0.08f), new Vector3(0f, 0f, 45f), p.ivory);
        for (int i = 0; i < 2; i++)
        {
            float y = -0.12f + i * 0.24f;
            Piece(PrimitiveType.Cube, $"Chevron{i}L", v, new Vector3(-0.1f, y, -0.06f), new Vector3(0.28f, 0.07f, 0.06f), new Vector3(0f, 0f, 35f), p.cyan);
            Piece(PrimitiveType.Cube, $"Chevron{i}R", v, new Vector3(0.1f, y, -0.06f), new Vector3(0.28f, 0.07f, 0.06f), new Vector3(0f, 0f, -35f), p.cyan);
        }
        return v;
    }

    // Violet capsule with two light bands.
    static Transform BuildBombVisual(GameObject root, Palette p)
    {
        Transform v = Visual(root);
        Piece(PrimitiveType.Capsule, "Cell", v, Vector3.zero, new Vector3(0.45f, 0.4f, 0.45f), new Vector3(0f, 0f, 90f), p.violet);
        Piece(PrimitiveType.Cylinder, "BandL", v, new Vector3(-0.2f, 0f, 0f), new Vector3(0.5f, 0.03f, 0.5f), new Vector3(0f, 0f, 90f), p.ivory);
        Piece(PrimitiveType.Cylinder, "BandR", v, new Vector3(0.2f, 0f, 0f), new Vector3(0.5f, 0.03f, 0.5f), new Vector3(0f, 0f, 90f), p.ivory);
        return v;
    }

    // ---------- Gates and pillars ----------

    const float GateHalfWidth = 5f, GateHalfHeight = 3.2f, Opening = 2.2f, BeamDepth = 0.6f;

    // Full-width gantry with a horizontal opening centred at openingY. Each solid band is one hazard beam whose
    // trigger matches its mesh; side posts sit outside the reachable area and have no collider.
    static void BuildGate(GameObject root, Palette p, float openingY)
    {
        root.layer = DefaultLayer;
        float low = openingY - Opening / 2f, high = openingY + Opening / 2f;
        Beam(root.transform, "BeamBottom", -GateHalfHeight, low, p);
        Beam(root.transform, "BeamTop", high, GateHalfHeight, p);
        Part(PrimitiveType.Cube, "PostL", root.transform, new Vector3(-5.2f, 0f, 0f), new Vector3(0.4f, 2f * GateHalfHeight, BeamDepth + 0.1f), Vector3.zero, p.graphite, DefaultLayer);
        Part(PrimitiveType.Cube, "PostR", root.transform, new Vector3(5.2f, 0f, 0f), new Vector3(0.4f, 2f * GateHalfHeight, BeamDepth + 0.1f), Vector3.zero, p.graphite, DefaultLayer);
    }

    static void Beam(Transform parent, string name, float bottom, float top, Palette p)
    {
        float height = top - bottom;
        Renderer beam = SolidPart(name, parent, new Vector3(0f, (bottom + top) / 2f, 0f),
            new Vector3(2f * GateHalfWidth, height, BeamDepth), p.graphite);
        Hazard(beam.gameObject, beam.transform, Vector3.one);
        // Yellow warning stripes on the face the ship sees (children, so they scale with the beam).
        int stripes = 5;
        for (int i = 0; i < stripes; i++)
        {
            float x = -0.4f + i * 0.2f;
            Part(PrimitiveType.Cube, $"Stripe{i}", beam.transform, new Vector3(x, 0f, -0.51f),
                new Vector3(0.06f, 0.9f, 0.02f), new Vector3(0f, 0f, 30f), p.stripe, HazardLayer);
        }
    }

    // Like BuilderKit.Part, but a reused beam keeps its BoxCollider (SolidHazard requires it).
    static Renderer SolidPart(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        Transform existing = parent.Find(name);
        if (!existing) return Part(PrimitiveType.Cube, name, parent, position, scale, Vector3.zero, material, HazardLayer);
        GameObject go = existing.gameObject;
        go.layer = HazardLayer;
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        Keep(go.transform);
        return renderer;
    }

    static void Hazard(GameObject go, Transform visual, Vector3 size)
    {
        go.layer = HazardLayer;
        var box = Get<BoxCollider>(go);
        box.isTrigger = true;
        box.center = Vector3.zero;
        box.size = size;
        Set(Get<SolidHazard>(go), ("damage", 25), ("visual", visual));
    }

    static void BuildPillar(GameObject root, Palette p)
    {
        var size = new Vector3(0.6f, 7f, 0.6f);
        Renderer column = Part(PrimitiveType.Cube, "Column", root.transform, Vector3.zero, size, Vector3.zero, p.graphite, HazardLayer);
        for (int i = 0; i < 4; i++)
            Part(PrimitiveType.Cube, $"Stripe{i}", column.transform, new Vector3(0f, -0.35f + i * 0.2f, -0.51f),
                new Vector3(1.02f, 0.04f, 0.02f), Vector3.zero, p.stripe, HazardLayer);
        Hazard(root, column.transform, size);
    }

    // ---------- Checkpoint arch ----------

    static void BuildArch(GameObject root, Palette p)
    {
        root.layer = DefaultLayer;
        foreach (Collider c in root.GetComponents<Collider>()) if (!(c is BoxCollider)) Object.DestroyImmediate(c);
        var trigger = Get<BoxCollider>(root);
        trigger.isTrigger = true;
        trigger.center = Vector3.zero;
        trigger.size = new Vector3(10f, 6f, 0.5f);

        Transform t = root.transform;
        Part(PrimitiveType.Cube, "PillarL", t, new Vector3(-5.5f, 0.5f, 0f), new Vector3(0.6f, 7f, 0.6f), Vector3.zero, p.graphite, DefaultLayer);
        Part(PrimitiveType.Cube, "PillarR", t, new Vector3(5.5f, 0.5f, 0f), new Vector3(0.6f, 7f, 0.6f), Vector3.zero, p.graphite, DefaultLayer);
        Part(PrimitiveType.Cube, "Lintel", t, new Vector3(0f, 3.6f, 0f), new Vector3(11.6f, 0.35f, 0.5f), Vector3.zero, p.ivory, DefaultLayer);
        Part(PrimitiveType.Cube, "LintelHigh", t, new Vector3(0f, 4.2f, 0f), new Vector3(11.6f, 0.25f, 0.4f), Vector3.zero, p.graphite, DefaultLayer);
        Renderer[] lights =
        {
            Part(PrimitiveType.Cube, "LightL", t, new Vector3(-5.15f, 0.5f, -0.2f), new Vector3(0.12f, 6f, 0.12f), Vector3.zero, p.arch, DefaultLayer),
            Part(PrimitiveType.Cube, "LightR", t, new Vector3(5.15f, 0.5f, -0.2f), new Vector3(0.12f, 6f, 0.12f), Vector3.zero, p.arch, DefaultLayer),
            Part(PrimitiveType.Cube, "LightTop", t, new Vector3(0f, 3.35f, -0.2f), new Vector3(10.2f, 0.12f, 0.12f), Vector3.zero, p.arch, DefaultLayer),
        };

        // The arch script scales the Wave node; the ring mesh is its child.
        Transform wave = Node("Wave", t, Vector3.zero, DefaultLayer).transform;
        Part(PrimitiveType.Cylinder, "Ring", wave, Vector3.zero, new Vector3(4f, 0.02f, 4f), new Vector3(90f, 0f, 0f), p.arch, DefaultLayer);

        var voice = Get<AudioSource>(root);
        voice.playOnAwake = false;
        voice.spatialBlend = 0.3f;
        voice.volume = 0.8f;

        Set(Get<CheckpointArch>(root), ("lights", lights.Cast<Object>().ToArray()), ("wave", wave), ("voice", voice),
            ("crossClip", Asset<AudioClip>(LevelSounds.CheckpointPath)));
    }
}
