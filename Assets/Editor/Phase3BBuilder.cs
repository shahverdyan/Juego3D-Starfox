using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using static BuilderKit;

// Builds the phase 3B content from the orbital meshes through the Editor API (no hand-edited YAML): pickups,
// gates, hazards, the sentry pad, the checkpoint arch, the four level-block templates and the LabBlocks test scene.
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
    public const string RouteBeaconPath = LevelFolder + "/RouteBeacon.prefab";
    public const string SentryPadPath = LevelFolder + "/SentryPad.prefab";
    public static readonly string[] OrePaths = { LevelFolder + "/OreHazard0.prefab", LevelFolder + "/OreHazard1.prefab" };
    public const string LabBlocksPath = "Assets/Scenes/LabBlocks.unity";

    public static readonly string[] GeneratedPrefabs =
    {
        SupplyRingPath, LaserUpgradePath, BombCellPath, ShieldBurstPath, LaserBurstPath, BombBurstPath,
        GateHighPath, GateLowPath, HazardPillarPath, CheckpointArchPath,
        RouteBeaconPath, SentryPadPath, OrePaths[0], OrePaths[1],
        BlockRocksPath, BlockDronesPath, BlockGatePath, BlockChargePath,
    };

    // A's first rocks: still used by his tiles and by the orbital preview.
    static readonly string[] RockPaths = { "Assets/Prefabs/RockHazard6.prefab", "Assets/Prefabs/RockHazard7.prefab", "Assets/Prefabs/RockHazard11.prefab" };
    const int DefaultLayer = Layers.Default, HazardLayer = Layers.Hazard, PickupLayer = Layers.Pickup;

    struct Palette { public Material hull, green, cyan, violet, stripe, arch; }

    [MenuItem("Tools/Brecha/Build Phase-3B")]
    static void BuildFromMenu() => BuildAll(true);

    public static void BuildAllBatch() => RunBatch(() => BuildAll(false));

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
        Save(RouteBeaconPath, root => BuildModelOnly(root, "RouteBeacon", p));
        Save(SentryPadPath, root => BuildModelOnly(root, "SentryPad", p));
        for (int i = 0; i < OrePaths.Length; i++)
        {
            string mesh = $"Ore{i}";
            Save(OrePaths[i], root => BuildOre(root, mesh, p));
        }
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
            hull = Asset<Material>(HullMaterialPath),
            // Only the bursts use these three: the prizes carry their colour painted on the mesh.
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
        Get<ParticleSystemRenderer>(root);
        FeedbackAssets.Configure(ps, 0.7f, Color.white, new ParticleSystem.MinMaxCurve(0.4f, 0.7f),
            new ParticleSystem.MinMaxCurve(2f, 5f), new ParticleSystem.MinMaxCurve(0.08f, 0.18f), 24);
        var main = ps.main;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;
    }

    static void BuildPickup(GameObject root, Pickup.Kind kind, ParticleSystem burst, Transform visual)
    {
        root.layer = PickupLayer;
        foreach (Collider c in root.GetComponents<Collider>()) if (!(c is SphereCollider)) Object.DestroyImmediate(c);
        var sphere = Get<SphereCollider>(root);
        sphere.isTrigger = true;
        sphere.radius = 0.9f;
        sphere.center = Vector3.zero;
        KinematicBody(root);

        Set(Get<Pickup>(root), ("kind", kind), ("amount", 30), ("visual", visual), ("burst", burst),
            ("collectClip", Asset<AudioClip>(LevelSounds.CollectPath)),
            ("noEffectClip", Asset<AudioClip>(LevelSounds.NoEffectPath)));
    }

    static Transform Visual(GameObject root) => Node("Visual", root.transform, Vector3.zero, PickupLayer).transform;

    // Hull plus a luminous part painted in the prize's own colour, the same one its burst uses. A glowing Lit
    // material washed out to white and the three prizes looked the same.
    static Transform PrizeVisual(GameObject root, string name, Vector3 euler, Palette p)
    {
        Transform v = Visual(root);
        Model(EncounterModels + name + "Hull.fbx", "Hull", v, Vector3.zero, euler, Vector3.one, p.hull, PickupLayer);
        Model(EncounterModels + name + "Glow.fbx", "Glow", v, Vector3.zero, euler, Vector3.one, p.hull, PickupLayer);
        return v;
    }

    // Segmented ring around a "+" sign.
    static Transform BuildRingVisual(GameObject root, Palette p) => PrizeVisual(root, "Supply", Vector3.zero, p);

    // Diamond frame with two chevrons inside.
    static Transform BuildLaserVisual(GameObject root, Palette p) => PrizeVisual(root, "Laser", Vector3.zero, p);

    // Caged cell lying across the flight path, so its glow shows between the bars.
    static Transform BuildBombVisual(GameObject root, Palette p) => PrizeVisual(root, "Bomb", new Vector3(0f, 90f, 0f), p);

    // ---------- Gates and pillars ----------

    const float GateHalfWidth = 5f, GateHalfHeight = 3.2f, Opening = 2.2f, BeamDepth = 0.6f;

    // A's gantry with a horizontal opening centred at openingY. Each solid band is one shutter whose trigger matches
    // its mesh; the gantry legs sit outside the reachable area and have no collider.
    static void BuildGate(GameObject root, Palette p, float openingY)
    {
        root.layer = DefaultLayer;
        float low = openingY - Opening / 2f, high = openingY + Opening / 2f;
        Beam(root.transform, "BeamBottom", -GateHalfHeight, low, p);
        Beam(root.transform, "BeamTop", high, GateHalfHeight, p);
        Model(OrbitalModels + "Gantry.fbx", "Gantry", root.transform, Vector3.zero, Vector3.zero,
            new Vector3(0.845f, 1f, 1f), p.hull, DefaultLayer);
    }

    static void Beam(Transform parent, string name, float bottom, float top, Palette p)
    {
        var size = new Vector3(2f * GateHalfWidth, top - bottom, BeamDepth);
        bool upper = top >= GateHalfHeight;
        GameObject beam = Node(name, parent, new Vector3(0f, (bottom + top) / 2f, 0f), HazardLayer);
        // The shutter is 10 wide and 1 high from its pivot (it hangs from the outer edge to the opening), and goes
        // from z -0.416 to 0.348: squeezed and centred so the mesh fills the volume that hurts and nothing more.
        const float depth = 0.764f, centre = -0.034f;
        float squeeze = size.z / depth;
        Renderer panel = Model(OrbitalModels + "Shutter.fbx", "Shutter", beam.transform,
            new Vector3(0f, (upper ? 0.5f : -0.5f) * size.y, -centre * squeeze), new Vector3(0f, 0f, upper ? 180f : 0f),
            new Vector3(size.x / 10f, size.y, squeeze), p.hull, HazardLayer);
        Hazard(beam, panel.transform, size);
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
        Renderer post = Model(EncounterModels + "HazardPost.fbx", "Post", root.transform, Vector3.zero, Vector3.zero,
            Vector3.one, p.hull, HazardLayer);
        Hazard(root, post.transform, new Vector3(0.6f, 7f, 0.6f));
    }

    // Unit radius: each instance sets its size through its scale.
    static void BuildOre(GameObject root, string mesh, Palette p)
    {
        root.layer = HazardLayer;
        var sphere = Get<SphereCollider>(root);
        sphere.isTrigger = true;
        sphere.center = Vector3.zero;
        sphere.radius = 1f;
        Renderer mineral = Model(OrbitalModels + mesh + ".fbx", "Mineral", root.transform, Vector3.zero, Vector3.zero,
            Vector3.one * 1.08f, p.hull, HazardLayer);
        Set(Get<RockHazard>(root), ("damage", 25), ("visual", mineral.transform), ("feedback", HazardFeedback(root)));
    }

    // Harmless scenery piece: one mesh, no collider.
    static void BuildModelOnly(GameObject root, string mesh, Palette p)
    {
        root.layer = DefaultLayer;
        Model(EncounterModels + mesh + ".fbx", "Model", root.transform, Vector3.zero, Vector3.zero, Vector3.one, p.hull, DefaultLayer);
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
        Model(EncounterModels + "CheckpointFrame.fbx", "Frame", t, Vector3.zero, Vector3.zero, Vector3.one, p.hull, DefaultLayer);
        Renderer[] lights = { Model(EncounterModels + "CheckpointLight.fbx", "Light", t, Vector3.zero, Vector3.zero, Vector3.one, p.arch, DefaultLayer) };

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

        var voice = Voice(root, 0.3f, 0.8f);

        Set(Get<CheckpointArch>(root), ("lights", lights.Cast<Object>().ToArray()), ("wave", wave), ("voice", voice),
            ("crossClip", Asset<AudioClip>(LevelSounds.CheckpointPath)));
    }

    // ---------- Block templates (local z: 0 at entry, 150 at exit; x/y 0 on the rail) ----------

    internal static EnemyHealth Enemy(string path) => Asset<GameObject>(path).GetComponent<EnemyHealth>();
    internal static Pickup Prize(string path) => Asset<GameObject>(path).GetComponent<Pickup>();

    // Root setup and what every template shares: harmless entry/exit beacons. The background is A's scenery.
    static void BlockFrame(GameObject root)
    {
        root.layer = DefaultLayer;
        foreach (Collider c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
        Get<LevelBlock>(root);
        foreach (float z in new[] { 5f, 145f })
        foreach (int side in new[] { -1, 1 })
            Instance(Asset<GameObject>(RouteBeaconPath), $"Beacon{(z < 75f ? "In" : "Out")}{(side < 0 ? "L" : "R")}", root.transform,
                new Vector3(side * 5.5f, -1.5f, z), Vector3.zero, Vector3.one);
    }

    static void Pillars(GameObject root, params float[] zs)
    {
        GameObject pillar = Asset<GameObject>(HazardPillarPath);
        foreach (float z in zs)
        foreach (int side in new[] { -1, 1 })
            Instance(pillar, $"Pillar{z:0}{(side < 0 ? "L" : "R")}", root.transform, new Vector3(side * 4.6f, 0f, z), Vector3.zero, Vector3.one);
    }

    internal static void Ore(GameObject root, string name, int variant, Vector3 at, float radius) =>
        Instance(Asset<GameObject>(OrePaths[variant % OrePaths.Length]), name, root.transform, at,
            new Vector3(at.x * 13f, at.y * 41f, at.z * 27f % 360f), Vector3.one * radius);

    const float SentryFoot = -1.82f; // sole of the turret below its own origin

    // Enemies of one wave. Every Sentry also gets a floor: the pad belongs to the block, so it is visible from afar
    // and stays after the turret is destroyed.
    internal static void Wave(GameObject root, float z, params (EnemyHealth prefab, Vector2 position, Pickup drop)[] slots) =>
        Wave(root, z, slots.Select(s => new WaveTrigger.Slot { prefab = s.prefab, position = s.position, drop = s.drop }).ToArray());

    internal static void Wave(GameObject root, float z, params WaveTrigger.Slot[] slots)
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
            slot.FindPropertyRelative("climb").floatValue = slots[i].climb;
            slot.FindPropertyRelative("holdSide").boolValue = slots[i].holdSide;
            if (slots[i].prefab.GetComponent<EnemyBehaviour>().Kind == EnemyBehaviour.Mode.Sentry)
                Instance(Asset<GameObject>(SentryPadPath), $"SentryPad{z:0}_{i}", root.transform,
                    new Vector3(slots[i].position.x, slots[i].position.y + SentryFoot, z), Vector3.zero, Vector3.one);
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
            Ore(root, $"Row{r}A", r, new Vector3(side * 3.1f, 1.3f, rows[r]), 1.1f);
            Ore(root, $"Row{r}B", r + 1, new Vector3(side * 3.1f, -1.3f, rows[r] + 1.5f), 1.1f);
            Ore(root, $"Row{r}C", r + 2, new Vector3(side * 1.1f, 0.2f * (r - 1.5f), rows[r] + 0.8f), 1.1f);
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
