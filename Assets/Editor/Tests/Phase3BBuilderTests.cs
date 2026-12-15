using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static TestUtil;

public class Phase3BBuilderTests
{
    const int PickupLayer = Layers.Pickup;
    readonly List<GameObject> spawned = new List<GameObject>();

    [OneTimeSetUp]
    public void BuildOnce() => Phase3BBuilder.BuildAll(false);

    [TearDown]
    public void TearDown()
    {
        foreach (var go in spawned) if (go) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    GameObject Place(string path)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(path));
        spawned.Add(go);
        Physics.SyncTransforms();
        return go;
    }

    [TestCase(Phase3BBuilder.SupplyRingPath, Pickup.Kind.Shield)]
    [TestCase(Phase3BBuilder.LaserUpgradePath, Pickup.Kind.Laser)]
    [TestCase(Phase3BBuilder.BombCellPath, Pickup.Kind.Bomb)]
    public void Pickups_HaveTriggerOnPickupLayer(string path, Pickup.Kind kind)
    {
        GameObject prefab = LoadPrefab(path);
        Assert.AreEqual(PickupLayer, prefab.layer);
        var sphere = prefab.GetComponent<SphereCollider>();
        Assert.IsTrue(sphere.isTrigger);
        Assert.GreaterOrEqual(sphere.radius, 0.9f);
        var pickup = prefab.GetComponent<Pickup>();
        Assert.AreEqual(kind, pickup.Type);
        var so = new SerializedObject(pickup);
        Assert.IsNotNull(so.FindProperty("burst").objectReferenceValue, "burst");
        Assert.IsNotNull(so.FindProperty("collectClip").objectReferenceValue, "collectClip");
        Assert.IsNotNull(so.FindProperty("noEffectClip").objectReferenceValue, "noEffectClip");
        Assert.IsNotNull(so.FindProperty("visual").objectReferenceValue, "visual");
        Assert.IsTrue(prefab.GetComponent<Rigidbody>().isKinematic);
    }

    [TestCase(Phase3BBuilder.GateHighPath, 0.1f, 2.3f)]
    [TestCase(Phase3BBuilder.GateLowPath, -2.3f, -0.1f)]
    public void Gates_OpeningIsClear(string path, float bandMin, float bandMax)
    {
        Bounds[] solids = Place(path).GetComponentsInChildren<BoxCollider>().Select(c => c.bounds).ToArray();
        Assert.IsNotEmpty(solids);
        for (float x = -4f; x <= 4f; x += 0.25f)
        for (float y = -2.5f; y <= 2.5f; y += 0.25f)
        {
            var point = new Vector3(x, y, 0f);
            bool inBand = y > bandMin + 1e-3f && y < bandMax - 1e-3f;
            bool blocked = solids.Any(b => b.Contains(point));
            if (inBand) Assert.IsFalse(blocked, $"opening blocked at {point}");
            else if (y < bandMin - 1e-3f || y > bandMax + 1e-3f) Assert.IsTrue(blocked, $"gap outside opening at {point}");
        }
    }

    [TestCase(Phase3BBuilder.GateHighPath)]
    [TestCase(Phase3BBuilder.GateLowPath)]
    [TestCase(Phase3BBuilder.HazardPillarPath)]
    public void Hazards_EveryColliderHasVisibleMesh(string path)
    {
        foreach (BoxCollider box in Place(path).GetComponentsInChildren<BoxCollider>())
        {
            Assert.IsTrue(box.isTrigger, box.name);
            Assert.AreEqual(7, box.gameObject.layer, box.name);
            Assert.IsNotNull(box.GetComponent<SolidHazard>(), box.name);
            Renderer visible = box.GetComponentsInChildren<Renderer>().FirstOrDefault();
            Assert.IsNotNull(visible, $"{box.name} has no mesh");
            Assert.That(Vector3.Distance(visible.bounds.size, box.bounds.size), Is.LessThan(0.05f), $"{box.name} volume != mesh");
        }
    }

    // ---------- F6: orbital meshes ----------

    static string MeshFile(MeshFilter f) => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(f.sharedMesh));

    [TestCase(Phase3BBuilder.GateHighPath, "Shutter", "Gantry")]
    [TestCase(Phase3BBuilder.GateLowPath, "Shutter", "Gantry")]
    [TestCase(Phase3BBuilder.HazardPillarPath, "HazardPost")]
    [TestCase(Phase3BBuilder.RouteBeaconPath, "RouteBeacon")]
    [TestCase(Phase3BBuilder.SentryPadPath, "SentryPad")]
    [TestCase(Phase3BBuilder.SupplyRingPath, "SupplyHull", "SupplyGlow")]
    [TestCase(Phase3BBuilder.LaserUpgradePath, "LaserHull", "LaserGlow")]
    [TestCase(Phase3BBuilder.BombCellPath, "BombHull", "BombGlow")]
    public void LevelPieces_UseOrbitalMeshes(string path, params string[] expected)
    {
        MeshFilter[] filters = LoadPrefab(path).GetComponentsInChildren<MeshFilter>(true);
        Assert.IsTrue(filters.All(f => f.sharedMesh), "missing mesh");
        CollectionAssert.AreEquivalent(expected, filters.Select(MeshFile).Distinct());
    }

    // Regression: with a bright glowing material the prizes clipped to white and could not be told apart.
    [TestCase(Phase3BBuilder.SupplyRingPath, 0.40f)]
    [TestCase(Phase3BBuilder.LaserUpgradePath, 0.52f)]
    [TestCase(Phase3BBuilder.BombCellPath, 0.73f)]
    public void Pickups_GlowIsPaintedInASaturatedColour(string path, float hue)
    {
        var glow = LoadPrefab(path).transform.Find("Visual/Glow");
        Assert.AreEqual("OrbitalWorld/Alloy", glow.GetComponent<Renderer>().sharedMaterial.shader.name);
        Mesh mesh = glow.GetComponent<MeshFilter>().sharedMesh;
        Color.RGBToHSV(mesh.colors[0], out float h, out float saturation, out _);
        Assert.AreEqual(hue, h, 0.04f);
        Assert.Greater(saturation, 0.7f);
        Assert.IsTrue(mesh.uv.All(uv => uv.y > 0.9f), "luminous");
    }

    [Test]
    public void Arch_FrameIsOrbitalAndItsLightsCanFlare()
    {
        GameObject arch = LoadPrefab(Phase3BBuilder.CheckpointArchPath);
        var names = arch.GetComponentsInChildren<MeshFilter>(true).Where(f => !f.name.StartsWith("Ring")).Select(MeshFile);
        CollectionAssert.AreEquivalent(new[] { "CheckpointFrame", "CheckpointLight" }, names);
        SerializedProperty lights = new SerializedObject(arch.GetComponent<CheckpointArch>()).FindProperty("lights");
        for (int i = 0; i < lights.arraySize; i++)
        {
            var light = (Renderer)lights.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.IsTrue(light.sharedMaterial.IsKeywordEnabled("_EMISSION"), light.name);
        }
    }

    // The gateway never hurts, so no part of it may stand where the ship can fly.
    [Test]
    public void Arch_FrameStaysOutOfReach()
    {
        foreach (MeshFilter part in Place(Phase3BBuilder.CheckpointArchPath).GetComponentsInChildren<MeshFilter>(true).Where(f => !f.name.StartsWith("Ring")))
            foreach (Vector3 vertex in part.sharedMesh.vertices)
            {
                Vector3 p = part.transform.TransformPoint(vertex);
                Assert.IsTrue(Mathf.Abs(p.x) > 4.8f || p.y > 3.4f, $"{part.name} at {p}");
            }
    }

    static IEnumerable<string> AllBlocks() => Templates.Concat(new[] { EncounterBuilder.B03Path, EncounterBuilder.B07Path });

    // A turret needs a floor: it stands exactly on a pad that belongs to the block and outlives it.
    [Test]
    public void EverySentryStandsOnAPad([ValueSource(nameof(AllBlocks))] string path)
    {
        GameObject block = LoadPrefab(path);
        Transform foot = LoadPrefab(Phase2BBuilder.SentryPath).transform.Find("Visual/Base");
        float sole = -foot.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y * 2f + FootTop(foot);
        Transform[] pads = block.transform.Cast<Transform>().Where(t => t.name.StartsWith("SentryPad")).ToArray();
        int sentries = 0;
        foreach (WaveTrigger wave in block.GetComponentsInChildren<WaveTrigger>(true))
            foreach (WaveTrigger.Slot slot in wave.Slots.Where(s => s.prefab.GetComponent<EnemyBehaviour>().Kind == EnemyBehaviour.Mode.Sentry))
            {
                sentries++;
                var expected = new Vector3(slot.position.x, slot.position.y + sole, wave.transform.position.z);
                Assert.IsTrue(pads.Any(p => Vector3.Distance(p.position, expected) < 0.03f), $"{wave.name}: no floor at {expected}");
            }
        Assert.AreEqual(sentries, pads.Length);
        Assert.IsTrue(pads.All(p => !p.GetComponentInChildren<Collider>()), "the floor never blocks shots");
    }

    static float FootTop(Transform foot) => foot.TransformPoint(foot.GetComponent<MeshFilter>().sharedMesh.bounds.max).y;

    [Test]
    public void GateBlock_HasASentryToStand() => Assert.AreEqual(1,
        LoadPrefab(Phase3BBuilder.BlockGatePath).transform.Cast<Transform>().Count(t => t.name.StartsWith("SentryPad")));

    // No grey rocks or old beacons left in the route.
    [Test]
    public void Blocks_UseNothingFromTheOldSet([ValueSource(nameof(AllBlocks))] string path)
    {
        string[] old = { "asteroid6", "asteroid7", "asteroid11", "unity default resources" };
        CollectionAssert.IsEmpty(LoadPrefab(path).GetComponentsInChildren<MeshFilter>(true).Select(MeshFile).Intersect(old));
    }

    [Test]
    public void Arch_TriggerCoversFlightBox()
    {
        GameObject arch = Place(Phase3BBuilder.CheckpointArchPath);
        Collider[] colliders = arch.GetComponentsInChildren<Collider>();
        Assert.AreEqual(1, colliders.Length, "only the crossing trigger");
        Bounds b = colliders[0].bounds;
        Assert.IsTrue(colliders[0].isTrigger);
        Assert.IsTrue(b.Contains(new Vector3(4.5f, 3f, 0f)) && b.Contains(new Vector3(-4.5f, -3f, 0f)));
        var so = new SerializedObject(arch.GetComponent<CheckpointArch>());
        Assert.IsNotNull(so.FindProperty("wave").objectReferenceValue, "wave");
        Assert.IsNotNull(so.FindProperty("crossClip").objectReferenceValue, "crossClip");
        Assert.Greater(so.FindProperty("lights").arraySize, 0, "lights");
        Assert.AreEqual(Vector3.one, ((Transform)so.FindProperty("wave").objectReferenceValue).localScale);
    }

    // The crossing wave must be a hollow ring (regression: a solid disc covered the screen when crossing).
    [Test]
    public void Arch_WaveIsHollowRing()
    {
        GameObject arch = Place(Phase3BBuilder.CheckpointArchPath);
        var so = new SerializedObject(arch.GetComponent<CheckpointArch>());
        var wave = (Transform)so.FindProperty("wave").objectReferenceValue;
        Renderer[] parts = wave.GetComponentsInChildren<Renderer>(true);
        Assert.GreaterOrEqual(parts.Length, 12, "ring segments");
        Vector3 centre = wave.position;
        foreach (Renderer r in parts)
        {
            Assert.IsFalse(r.bounds.Contains(centre), $"{r.name} covers the centre of the wave");
            float inner = Vector2.Distance(new Vector2(r.bounds.center.x, r.bounds.center.y), new Vector2(centre.x, centre.y));
            Assert.Greater(inner, 1.5f, $"{r.name} too close to the centre");
        }
    }

    [Test]
    public void Builder_Phase3IsIdempotent()
    {
        string[] paths = Phase3BBuilder.GeneratedPrefabs;
        var before = paths.ToDictionary(p => p, Hash);
        Phase3BBuilder.BuildAll(false);
        foreach (string p in paths) Assert.AreEqual(before[p], Hash(p), p);
    }

    // ---------- Block templates ----------

    static readonly string[] Templates =
    {
        Phase3BBuilder.BlockRocksPath, Phase3BBuilder.BlockDronesPath, Phase3BBuilder.BlockGatePath, Phase3BBuilder.BlockChargePath,
    };

    const float LimitX = 4f, LimitY = 2.5f, Interior = 3.5f;

    // Obstacle volumes (rocks and solid hazards) of a placed template.
    static Bounds[] Obstacles(GameObject block) => block.GetComponentsInChildren<Collider>()
        .Where(c => c.GetComponent<RockHazard>() || c.GetComponent<SolidHazard>()).Select(c => c.bounds).ToArray();

    static bool IsInterior(Bounds b) => b.min.x < Interior && b.max.x > -Interior;

    static bool IsMobile(WaveTrigger wave) => wave.Slots.Any(s => s.prefab &&
        s.prefab.GetComponent<EnemyBehaviour>() is EnemyBehaviour e && e.Kind != EnemyBehaviour.Mode.Sentry);

    [Test]
    public void Templates_FreeLaneEverywhere([ValueSource(nameof(Templates))] string path)
    {
        Bounds[] obstacles = Obstacles(Place(path));
        for (float z = 0f; z < LevelBlock.Length; z += 1f)
        {
            Bounds[] slice = obstacles.Where(b => b.min.z <= z && b.max.z >= z).ToArray();
            bool free = false;
            for (float x = -LimitX; x <= LimitX && !free; x += 0.25f)
            for (float y = -LimitY; y <= LimitY && !free; y += 0.25f)
                free = slice.All(b => b.min.x >= x + 1f || b.max.x <= x - 1f || b.min.y >= y + 1f || b.max.y <= y - 1f);
            Assert.IsTrue(free, $"{path}: no 2x2 lane at z={z}");
        }
    }

    [Test]
    public void Templates_SafeStart([ValueSource(nameof(Templates))] string path)
    {
        GameObject block = Place(path);
        foreach (Bounds b in Obstacles(block).Where(IsInterior))
            Assert.GreaterOrEqual(b.min.z, 20f, $"{path}: obstacle in the safe start");
        foreach (WaveTrigger wave in block.GetComponentsInChildren<WaveTrigger>())
            Assert.That(wave.transform.position.z, Is.InRange(49f, 114f), $"{path}: {wave.name}");
    }

    [Test]
    public void Templates_MobileWavesInOpenStretch([ValueSource(nameof(Templates))] string path)
    {
        GameObject block = Place(path);
        Bounds[] interior = Obstacles(block).Where(IsInterior).ToArray();
        foreach (WaveTrigger wave in block.GetComponentsInChildren<WaveTrigger>().Where(IsMobile))
        {
            float z = wave.transform.position.z, from = z - 29f, to = z + 56f;
            foreach (Bounds b in interior)
                Assert.IsTrue(b.max.z < from || b.min.z > to, $"{path}: obstacle at z={b.center.z} inside {wave.name} window");
        }
    }

    [TestCase(Phase3BBuilder.BlockRocksPath, Pickup.Kind.Laser, EnemyBehaviour.Mode.Scout)]
    [TestCase(Phase3BBuilder.BlockDronesPath, Pickup.Kind.Shield, EnemyBehaviour.Mode.Scout)]
    [TestCase(Phase3BBuilder.BlockGatePath, Pickup.Kind.Bomb, EnemyBehaviour.Mode.Sentry)]
    [TestCase(Phase3BBuilder.BlockChargePath, Pickup.Kind.Shield, EnemyBehaviour.Mode.Charger)]
    public void Templates_PrizesAsSpecified(string path, Pickup.Kind kind, EnemyBehaviour.Mode carrier)
    {
        var drops = LoadPrefab(path).GetComponentsInChildren<WaveTrigger>().SelectMany(w => w.Slots).Where(s => s.drop).ToArray();
        Assert.AreEqual(1, drops.Length, path);
        Assert.AreEqual(kind, drops[0].drop.Type);
        Assert.AreEqual(carrier, drops[0].prefab.GetComponent<EnemyBehaviour>().Kind);
    }

    [Test]
    public void Templates_BeaconsHaveNoColliders([ValueSource(nameof(Templates))] string path)
    {
        GameObject block = Place(path);
        Assert.IsNotNull(block.GetComponent<LevelBlock>());
        foreach (Transform child in block.transform)
        {
            if (child.name.StartsWith("Beacon") || child.name.StartsWith("Far"))
                Assert.IsEmpty(child.GetComponentsInChildren<Collider>(), child.name);
            if (child.name.StartsWith("Pillar"))
                Assert.That(child.position.z, Is.InRange(20f, 130f), child.name);
        }
    }

    // ---------- LabBlocks ----------

    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    [Test]
    public void LabBlocks_NotInBuildAndSampleSceneUnchanged()
    {
        string before = Hash(SampleScenePath);
        Phase3BBuilder.BuildAll(false);
        Assert.AreEqual(before, Hash(SampleScenePath));
        Assert.IsFalse(EditorBuildSettings.scenes.Any(s => s.path == Phase3BBuilder.LabBlocksPath));
    }

    [Test]
    public void LabBlocks_RunnerWired()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Phase3BBuilder.LabBlocksPath,
            UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            LabBlockRunner runner = roots.Select(r => r.GetComponentInChildren<LabBlockRunner>(true)).First(r => r);
            var so = new SerializedObject(runner);
            Assert.IsNotNull(so.FindProperty("player").objectReferenceValue, "player");
            Assert.IsNotNull(so.FindProperty("arch").objectReferenceValue, "arch");
            Assert.AreEqual(6, so.FindProperty("entries").arraySize);
            foreach (TileCreator tiles in roots.SelectMany(r => r.GetComponentsInChildren<TileCreator>(true)))
                Assert.IsFalse(tiles.enabled, "TileCreator");
            foreach (CombatWave wave in roots.SelectMany(r => r.GetComponentsInChildren<CombatWave>(true)))
                Assert.IsFalse(wave.enabled, "CombatWave");
        }
        finally
        {
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        }
    }

    // ---------- F5: shared ImpactFeedback ----------

    static readonly string[] RockHazardPaths =
        { "Assets/Prefabs/RockHazard6.prefab", "Assets/Prefabs/RockHazard7.prefab", "Assets/Prefabs/RockHazard11.prefab" };

    static void AssertHazardFeedback(ImpactFeedback fb)
    {
        Assert.IsNotNull(fb);
        Assert.AreEqual(FeedbackAssets.HazardSparkPath, AssetDatabase.GetAssetPath(Ref(fb, "effect")));
        Assert.AreEqual(LevelSounds.HazardHitPath, AssetDatabase.GetAssetPath(Ref(fb, "clip")));
        Assert.IsNull(Ref(fb, "voice"), "plays at the contact point");
    }

    [TestCase(Phase3BBuilder.GateHighPath)]
    [TestCase(Phase3BBuilder.GateLowPath)]
    [TestCase(Phase3BBuilder.HazardPillarPath)]
    public void SolidHazardsHaveFeedback(string path)
    {
        foreach (SolidHazard hazard in LoadPrefab(path).GetComponentsInChildren<SolidHazard>(true))
            AssertHazardFeedback((ImpactFeedback)Ref(hazard, "feedback"));
    }

    [TestCase("Assets/Prefabs/RockHazard6.prefab")]
    [TestCase("Assets/Prefabs/RockHazard7.prefab")]
    [TestCase("Assets/Prefabs/RockHazard11.prefab")]
    public void RocksHaveFeedback(string path)
    {
        GameObject rock = LoadPrefab(path);
        var hazard = rock.GetComponent<RockHazard>();
        Assert.IsNotNull(hazard);
        AssertHazardFeedback((ImpactFeedback)Ref(hazard, "feedback"));
        Assert.IsNotNull(rock.GetComponent<SphereCollider>(), "original volume kept");
        Assert.IsNotNull(Ref(hazard, "visual"), "original visual kept");
        Assert.IsNotEmpty(rock.GetComponentsInChildren<Renderer>(true));
    }

    [Test]
    public void RockPrefabsRebuildIdentically()
    {
        var before = RockHazardPaths.ToDictionary(p => p, Hash);
        Phase3BBuilder.BuildAll(false);
        foreach (string p in RockHazardPaths) Assert.AreEqual(before[p], Hash(p), p);
    }
    [TestCase(Phase3BBuilder.ShieldBurstPath)]
    [TestCase(Phase3BBuilder.LaserBurstPath)]
    [TestCase(Phase3BBuilder.BombBurstPath)]
    public void Bursts_AreOneShotSparksWithoutShadows(string path)
    {
        var ps = LoadPrefab(path).GetComponent<ParticleSystem>();
        Assert.IsFalse(ps.main.loop);
        Assert.AreEqual(ParticleSystemStopAction.Destroy, ps.main.stopAction);
        Assert.AreEqual(24, ps.emission.GetBurst(0).count.constant);
        Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, ps.GetComponent<ParticleSystemRenderer>().shadowCastingMode);
    }
}
