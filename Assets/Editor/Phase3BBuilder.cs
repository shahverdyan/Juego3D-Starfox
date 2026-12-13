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
    public const string BlockRocksPath = LevelFolder + "/BlockRocks.prefab";
    public const string BlockDronesPath = LevelFolder + "/BlockDrones.prefab";
    public const string BlockGatePath = LevelFolder + "/BlockGate.prefab";
    public const string BlockChargePath = LevelFolder + "/BlockCharge.prefab";
    public const string LabBlocksPath = "Assets/Scenes/LabBlocks.unity";

    public static readonly string[] GeneratedPrefabs =
    {
        SupplyRingPath, LaserUpgradePath, BombCellPath, ShieldBurstPath, LaserBurstPath, BombBurstPath,
        GateHighPath, GateLowPath, HazardPillarPath, CheckpointArchPath,
        BlockRocksPath, BlockDronesPath, BlockGatePath, BlockChargePath,
    };

    const string SparkMaterialPath = "Assets/Materials/IonSpark.mat";
    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    const string BeaconPath = "Assets/Prefabs/Beacon.prefab";
    static readonly string[] RockPaths = { "Assets/Prefabs/RockHazard6.prefab", "Assets/Prefabs/RockHazard7.prefab", "Assets/Prefabs/RockHazard11.prefab" };
    static readonly string[] FarRockPaths = { "Assets/Prefabs/asteroid6.prefab", "Assets/Prefabs/asteroid7.prefab", "Assets/Prefabs/asteroid11.prefab" };
    const int DefaultLayer = Layers.Default, HazardLayer = Layers.Hazard, PickupLayer = Layers.Pickup;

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
        FeedbackAssets.HazardSpark();
        UpgradeRocks();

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

        var blocks = new[]
        {
            Save(BlockRocksPath, BuildRocks), Save(BlockDronesPath, BuildDrones),
            Save(BlockGatePath, BuildGateBlock), Save(BlockChargePath, BuildCharge),
        };
        AssetDatabase.SaveAssets();
        BuildLabBlocks(blocks);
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

    // Each solid band: an unscaled root holding the hazard trigger, a scaled "Body" mesh and the warning stripes
    // in real units. Stripes must not be children of the scaled mesh: a tilted child of a non-uniformly scaled
    // parent gets sheared and pokes out of the beam.
    static void Beam(Transform parent, string name, float bottom, float top, Palette p)
    {
        float height = top - bottom, width = 2f * GateHalfWidth;
        GameObject beam = Node(name, parent, new Vector3(0f, (bottom + top) / 2f, 0f), HazardLayer);
        // Older builds made the beam itself a cube: drop that mesh so only Body renders.
        if (beam.TryGetComponent(out MeshRenderer oldRenderer)) Object.DestroyImmediate(oldRenderer);
        if (beam.TryGetComponent(out MeshFilter oldFilter)) Object.DestroyImmediate(oldFilter);

        var size = new Vector3(width, height, BeamDepth);
        Renderer body = Part(PrimitiveType.Cube, "Body", beam.transform, Vector3.zero, size, Vector3.zero, p.graphite, HazardLayer);
        body.transform.SetAsFirstSibling();
        Hazard(beam, beam.transform, size);

        // Tilted stripes sized so their rotated extent stays inside the beam with a small margin.
        const float tilt = 30f, stripeWidth = 0.35f, margin = 0.08f, pitch = 1.2f;
        float sin = Mathf.Sin(tilt * Mathf.Deg2Rad), cos = Mathf.Cos(tilt * Mathf.Deg2Rad);
        float length = Mathf.Max(0.1f, (height - 2f * margin - stripeWidth * sin) / cos);
        float halfSpanX = (length * sin + stripeWidth * cos) / 2f;
        float usable = GateHalfWidth - margin - halfSpanX;
        int count = Mathf.Max(3, Mathf.FloorToInt(2f * usable / pitch) + 1);
        for (int i = 0; i < count; i++)
        {
            float x = -usable + i * (2f * usable / (count - 1));
            Part(PrimitiveType.Cube, $"Stripe{i}", beam.transform, new Vector3(x, 0f, -BeamDepth / 2f - 0.01f),
                new Vector3(stripeWidth, length, 0.02f), new Vector3(0f, 0f, tilt), p.stripe, HazardLayer);
        }
    }

    static void Hazard(GameObject go, Transform visual, Vector3 size)
    {
        go.layer = HazardLayer;
        var box = Get<BoxCollider>(go);
        box.isTrigger = true;
        box.center = Vector3.zero;
        box.size = size;
        Set(Get<SolidHazard>(go), ("damage", 25), ("visual", visual), ("feedback", HazardFeedback(go)));
    }

    // Spark and thud at the contact point, played from the point itself so it survives the piece.
    static ImpactFeedback HazardFeedback(GameObject go)
    {
        var fb = Get<ImpactFeedback>(go);
        Set(fb, ("effect", Asset<GameObject>(FeedbackAssets.HazardSparkPath).GetComponent<ParticleSystem>()),
            ("voice", null), ("clip", Asset<AudioClip>(LevelSounds.HazardHitPath)), ("volume", 0.7f));
        return fb;
    }

    // A's F1 rocks get the same answer. Edited in place through the Editor API: BuilderKit.Save would remove
    // every child this builder does not create. Runs before the blocks, which hold instances of these rocks.
    static void UpgradeRocks()
    {
        foreach (string path in RockPaths)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Set(root.GetComponent<RockHazard>(), ("feedback", HazardFeedback(root)));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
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

        // The arch script scales the Wave node. The ring is hollow, built from thin segments,
        // so the expanding wave frames the corridor instead of covering the screen.
        Transform wave = Node("Wave", t, Vector3.zero, DefaultLayer).transform;
        const int segments = 24;
        const float radius = 2f, band = 0.12f;
        float chord = 2f * radius * Mathf.Sin(Mathf.PI / segments) * 1.05f;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * 360f / segments;
            float rad = angle * Mathf.Deg2Rad;
            Part(PrimitiveType.Cube, $"Ring{i}", wave, new Vector3(radius * Mathf.Cos(rad), radius * Mathf.Sin(rad), 0f),
                new Vector3(band, chord, 0.04f), new Vector3(0f, 0f, angle), p.arch, DefaultLayer);
        }

        var voice = Get<AudioSource>(root);
        voice.playOnAwake = false;
        voice.spatialBlend = 0.3f;
        voice.volume = 0.8f;

        Set(Get<CheckpointArch>(root), ("lights", lights.Cast<Object>().ToArray()), ("wave", wave), ("voice", voice),
            ("crossClip", Asset<AudioClip>(LevelSounds.CheckpointPath)));
    }

    // ---------- Block templates (local z: 0 at entry, 150 at exit; x/y 0 on the rail) ----------

    static EnemyHealth Enemy(string path) => Asset<GameObject>(path).GetComponent<EnemyHealth>();
    static Pickup Prize(string path) => Asset<GameObject>(path).GetComponent<Pickup>();

    // Root setup and what every template shares: harmless entry/exit beacons at x = +-5.5 and far decor.
    static void BlockFrame(GameObject root)
    {
        root.layer = DefaultLayer;
        foreach (Collider c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
        Get<LevelBlock>(root);
        GameObject beacon = Asset<GameObject>(BeaconPath);
        foreach (float z in new[] { 5f, 145f })
        foreach (int side in new[] { -1, 1 })
            Instance(beacon, $"Beacon{(z < 75f ? "In" : "Out")}{(side < 0 ? "L" : "R")}", root.transform,
                new Vector3(side * 5.5f, -1.5f, z), Vector3.zero, Vector3.one);
        (float x, float y, float z, float s)[] far = { (-12f, -3f, 30f, 4f), (13f, 2f, 70f, 5f), (-14f, 3f, 110f, 3.5f), (11f, -4f, 135f, 4.5f) };
        for (int i = 0; i < far.Length; i++)
            Instance(Asset<GameObject>(FarRockPaths[i % FarRockPaths.Length]), $"FarRock{i}", root.transform,
                new Vector3(far[i].x, far[i].y, far[i].z), new Vector3(0f, i * 70f, i * 25f), Vector3.one * far[i].s);
        Instance(beacon, "FarBeaconL", root.transform, new Vector3(-10f, -2f, 90f), Vector3.zero, Vector3.one * 3f);
        Instance(beacon, "FarBeaconR", root.transform, new Vector3(10f, -2f, 20f), Vector3.zero, Vector3.one * 3f);
    }

    static void Pillars(GameObject root, params float[] zs)
    {
        GameObject pillar = Asset<GameObject>(HazardPillarPath);
        foreach (float z in zs)
        foreach (int side in new[] { -1, 1 })
            Instance(pillar, $"Pillar{z:0}{(side < 0 ? "L" : "R")}", root.transform, new Vector3(side * 4.6f, 0f, z), Vector3.zero, Vector3.one);
    }

    static void Rock(GameObject root, string name, int kind, Vector3 at, float scale) =>
        Instance(Asset<GameObject>(RockPaths[kind % RockPaths.Length]), name, root.transform, at,
            new Vector3(at.z * 7f % 360f, at.x * 40f % 360f, 0f), Vector3.one * scale);

    static void Wave(GameObject root, float z, params (EnemyHealth prefab, Vector2 position, Pickup drop)[] slots)
    {
        GameObject node = Node($"Wave{z:0}", root.transform, new Vector3(0f, 0f, z), DefaultLayer);
        var so = new SerializedObject(Get<WaveTrigger>(node));
        SerializedProperty list = so.FindProperty("slots");
        list.arraySize = slots.Length;
        for (int i = 0; i < slots.Length; i++)
        {
            SerializedProperty slot = list.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("prefab").objectReferenceValue = slots[i].prefab;
            slot.FindPropertyRelative("position").vector2Value = slots[i].position;
            slot.FindPropertyRelative("drop").objectReferenceValue = slots[i].drop;
        }
        so.FindProperty("spawnDistance").floatValue = 29f;
        so.FindProperty("minAhead").floatValue = 6f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Four rows of rocks alternating sides (each leaves the other side open), then a Scout pair whose
    // first Scout carries the laser upgrade.
    static void BuildRocks(GameObject root)
    {
        BlockFrame(root);
        float[] rows = { 25f, 40f, 55f, 70f };
        for (int r = 0; r < rows.Length; r++)
        {
            float side = r % 2 == 0 ? -1f : 1f;
            Rock(root, $"Row{r}A", r, new Vector3(side * 3.1f, 1.3f, rows[r]), 1.6f);
            Rock(root, $"Row{r}B", r + 1, new Vector3(side * 3.1f, -1.3f, rows[r] + 1.5f), 1.6f);
            Rock(root, $"Row{r}C", r + 2, new Vector3(side * 1.1f, 0.2f * (r - 1.5f), rows[r] + 0.8f), 1.6f);
        }
        Pillars(root, 30f, 62f);
        Wave(root, 114f, (Enemy(Phase2BBuilder.ScoutPath), new Vector2(-2.5f, 1.2f), Prize(LaserUpgradePath)),
            (Enemy(Phase2BBuilder.ScoutPath), new Vector2(2.5f, -1.2f), null));
    }

    // Two Scout crossings at different heights; no rocks in the flight space, the waves cover the stretch.
    static void BuildDrones(GameObject root)
    {
        BlockFrame(root);
        Pillars(root, 35f, 95f);
        Wave(root, 49f, (Enemy(Phase2BBuilder.ScoutPath), new Vector2(-2.5f, 1.5f), Prize(SupplyRingPath)),
            (Enemy(Phase2BBuilder.ScoutPath), new Vector2(2.5f, 1.5f), null));
        Wave(root, 114f, (Enemy(Phase2BBuilder.ScoutPath), new Vector2(-2.5f, -1.5f), null),
            (Enemy(Phase2BBuilder.ScoutPath), new Vector2(2.5f, -1.5f), null));
    }

    // High then low gate with a Sentry between them carrying a bomb cell.
    static void BuildGateBlock(GameObject root)
    {
        BlockFrame(root);
        Instance(Asset<GameObject>(GateHighPath), "GateHigh", root.transform, new Vector3(0f, 0f, 45f), Vector3.zero, Vector3.one);
        Instance(Asset<GameObject>(GateLowPath), "GateLow", root.transform, new Vector3(0f, 0f, 100f), Vector3.zero, Vector3.one);
        Pillars(root, 25f, 72f, 125f);
        Wave(root, 72f, (Enemy(Phase2BBuilder.SentryPath), new Vector2(2.8f, -1.8f), Prize(BombCellPath)));
    }

    // A Charger carrying a supply ring, then a calm recovery stretch with one Scout.
    static void BuildCharge(GameObject root)
    {
        BlockFrame(root);
        Pillars(root, 128f);
        Wave(root, 49f, (Enemy(Phase2BBuilder.ChargerPath), Vector2.zero, Prize(SupplyRingPath)));
        Wave(root, 114f, (Enemy(Phase2BBuilder.ScoutPath), new Vector2(-2.5f, 0.5f), null));
    }

    // ---------- LabBlocks ----------

    // Generated once as a copy of today's SampleScene (before A's F3 work); later builds only rewire the runner.
    static void BuildLabBlocks(GameObject[] blocks)
    {
        if (!File.Exists(LabBlocksPath))
        {
            File.Copy(SampleScenePath, LabBlocksPath);
            AssetDatabase.ImportAsset(LabBlocksPath, ImportAssetOptions.ForceUpdate);
        }

        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        bool labOpen = previous.Any(s => s.path == LabBlocksPath);
        if (labOpen) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var scene = EditorSceneManager.OpenScene(LabBlocksPath, OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (TileCreator tiles in roots.SelectMany(r => r.GetComponentsInChildren<TileCreator>(true))) tiles.enabled = false;
            foreach (CombatWave wave in roots.SelectMany(r => r.GetComponentsInChildren<CombatWave>(true))) wave.enabled = false;
            PlayerHealth player = roots.Select(r => r.GetComponentInChildren<PlayerHealth>(true)).FirstOrDefault(h => h)
                ?? throw new InvalidOperationException("LabBlocks: no PlayerHealth found");

            GameObject runnerGo = roots.FirstOrDefault(r => r.name == "LabBlockRunner");
            if (!runnerGo)
            {
                runnerGo = new GameObject("LabBlockRunner");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(runnerGo, scene);
            }
            var runner = Get<LabBlockRunner>(runnerGo);
            var so = new SerializedObject(runner);
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("arch").objectReferenceValue = Asset<GameObject>(CheckpointArchPath).GetComponent<CheckpointArch>();
            // R, D, (arch 1) G, C, (arch 2) R' and a mirrored D to fly out of the second checkpoint.
            (GameObject block, bool mirror, int arch)[] entries =
            {
                (blocks[0], false, 0), (blocks[1], false, 0), (blocks[2], false, 1),
                (blocks[3], false, 0), (blocks[0], true, 2), (blocks[1], true, 0),
            };
            SerializedProperty list = so.FindProperty("entries");
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("block").objectReferenceValue = entries[i].block.GetComponent<LevelBlock>();
                e.FindPropertyRelative("mirror").boolValue = entries[i].mirror;
                e.FindPropertyRelative("checkpointBefore").intValue = entries[i].arch;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
        if (labOpen && !Application.isBatchMode) EditorSceneManager.RestoreSceneManagerSetup(previous);
    }
}
