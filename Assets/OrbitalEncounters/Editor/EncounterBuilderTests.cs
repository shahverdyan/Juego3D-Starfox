using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TestUtil;
using Object = UnityEngine.Object;

public class EncounterBuilderTests
{
    const string SampleScene = "Assets/Scenes/SampleScene.unity";
    const float ReachX = 4f, ReachY = 2.5f; // flight limits
    static readonly Vector2 HalfShip = new Vector2(0.37f, 0.16f); // half of the ship's box

    string sampleBefore;

    [OneTimeSetUp]
    public void BuildOnce()
    {
        sampleBefore = Hash(SampleScene);
        EncounterBuilder.BuildAll(false);
    }

    static WaveTrigger[] Waves(string path) =>
        LoadPrefab(path).GetComponentsInChildren<WaveTrigger>(true).OrderBy(w => w.transform.position.z).ToArray();

    [TestCase(EncounterBuilder.B03Path)]
    [TestCase(EncounterBuilder.B07Path)]
    public void Blocks_MeetTheContractWithA(string path)
    {
        GameObject block = LoadPrefab(path);
        Assert.IsTrue(block.activeSelf);
        Assert.IsTrue(block.TryGetComponent<LevelBlock>(out _));
        Assert.IsEmpty(block.GetComponentsInChildren<OrbitalSection>(true), "scenery belongs to A");
        foreach (Transform t in block.GetComponentsInChildren<Transform>(true))
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);
        foreach (MeshFilter f in block.GetComponentsInChildren<MeshFilter>(true)) Assert.IsTrue(f.sharedMesh, f.name);
        foreach (Component c in block.GetComponentsInChildren<Component>(true).Where(c => c is WaveTrigger || c is RockHazard || c is SolidHazard))
        {
            Assert.GreaterOrEqual(c.transform.position.z, 0f, c.name);
            Assert.Less(c.transform.position.z, LevelBlock.Length, c.name);
        }
    }

    // Two Scouts that meet are one easy target, so each keeps its own path from entry to exit.
    [TestCase(EncounterBuilder.B03Path)]
    [TestCase(EncounterBuilder.B07Path)]
    public void ScoutsOfAWaveNeverBunchUp(string path)
    {
        foreach (WaveTrigger wave in Waves(path))
        {
            WaveTrigger.Slot[] scouts = wave.Slots.Where(s => s.prefab.GetComponent<EnemyBehaviour>().Kind == EnemyBehaviour.Mode.Scout).ToArray();
            foreach (WaveTrigger.Slot s in scouts)
            {
                Assert.LessOrEqual(Mathf.Abs(s.position.y), 2.1f + 1e-3f, $"{path} {wave.name}");
                Assert.LessOrEqual(Mathf.Abs(s.position.y + s.climb), 2.1f + 1e-3f, $"{path} {wave.name}");
            }
            for (int a = 0; a < scouts.Length; a++)
            for (int b = 0; b < a; b++)
            for (int step = 0; step <= 100; step++)
                Assert.GreaterOrEqual(Vector2.Distance(At(scouts[a], step / 100f), At(scouts[b], step / 100f)), 1.5f,
                    $"{path} {wave.name}: Scouts {b} and {a} at {step}%");
        }
    }

    static Vector2 At(WaveTrigger.Slot s, float progress) =>
        EnemyBehaviour.ScoutPosition(s.position, s.climb, s.holdSide, 6f, progress);

    [Test]
    public void B03_EndsWithTwoScoutsAtDifferentHeights()
    {
        WaveTrigger wave = Waves(EncounterBuilder.B03Path).Single();
        Assert.AreEqual(2, wave.Slots.Count);
        Assert.IsTrue(wave.Slots.All(s => AssetDatabase.GetAssetPath(s.prefab) == Phase2BBuilder.ScoutPath));
        Assert.AreNotEqual(wave.Slots[0].position.y, wave.Slots[1].position.y);
    }

    // Every row must be passable without a barrel roll, and the open side must alternate.
    [Test]
    public void B03_EachOreRowLeavesAWideLaneOnAlternatingSides()
    {
        var rows = LoadPrefab(EncounterBuilder.B03Path).GetComponentsInChildren<RockHazard>(true)
            .GroupBy(r => Mathf.RoundToInt(r.transform.position.z / 20f)).OrderBy(g => g.Key).ToArray();
        Assert.AreEqual(4, rows.Length);
        float lastSide = 0f;
        foreach (var row in rows)
        {
            var open = new List<float>();
            for (float x = -ReachX; x <= ReachX + 1e-3f; x += 0.1f)
                if (Enumerable.Range(-5, 11).All(i => row.All(r => Clears(r, x, i * ReachY / 5f)))) open.Add(x);
            Assert.GreaterOrEqual(open.Count, 16, $"lane of row {row.Key}"); // 1.5 u of free centre positions
            float side = Mathf.Sign(open.Average());
            Assert.AreNotEqual(lastSide, side, "zigzag");
            lastSide = side;
        }
    }

    // The route resizes the ore and sweeps it across the lane (OrbitalObstacleMotion): the open side must stay open
    // all the way to the crossing, wherever B03 sits in the route and also when mirrored.
    [TestCase(300, false)]
    [TestCase(300, true)]
    [TestCase(1650, false)]
    public void B03_KeepsItsLanesWhenTheRouteMovesTheOre(int origin, bool mirror)
    {
        OrbitalObstacleMotion.Settings settings = RouteObstacles();
        var ship = new GameObject("Pilot", typeof(PlayerHealth), typeof(Rigidbody));
        ship.GetComponent<Rigidbody>().isKinematic = true;
        var open = new Dictionary<int, HashSet<int>>();
        try
        {
            for (int distance = -60; distance <= 90; distance += 2)
            {
                ship.transform.position = Vector3.forward * (origin + distance);
                Physics.SyncTransforms();
                GameObject block = Object.Instantiate(LoadPrefab(EncounterBuilder.B03Path), Vector3.forward * origin, Quaternion.identity);
                try
                {
                    var player = ship.GetComponent<PlayerHealth>();
                    block.GetComponent<LevelBlock>().Setup(player, ship.transform, mirror);
                    OrbitalObstacleMotion.Install(block.GetComponent<LevelBlock>(), player, settings);
                    foreach (var row in block.GetComponentsInChildren<RockHazard>().GroupBy(r => Mathf.RoundToInt((r.transform.position.z - origin) / 20f)))
                    {
                        var free = Enumerable.Range(-40, 81).Where(x => Enumerable.Range(-5, 11).All(y => row.All(r => Clears(r, x * 0.1f, y * ReachY / 5f))));
                        if (open.TryGetValue(row.Key, out var lane)) lane.IntersectWith(free);
                        else open[row.Key] = new HashSet<int>(free);
                    }
                }
                finally { Object.DestroyImmediate(block); }
            }
        }
        finally { Object.DestroyImmediate(ship); }
        Assert.AreEqual(4, open.Count);
        string widths = string.Join(", ", open.OrderBy(o => o.Key).Select(o => $"{o.Key}:{o.Value.Count}"));
        Assert.IsTrue(open.Values.All(lane => lane.Count >= 11), "free tenths per row " + widths); // 1 u of free centre positions
    }

    static OrbitalObstacleMotion.Settings RouteObstacles()
    {
        var scene = EditorSceneManager.OpenPreviewScene(SampleScene);
        try
        {
            var route = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TileCreator>(true)).Single();
            return (OrbitalObstacleMotion.Settings)new SerializedObject(route).FindProperty("obstacles").boxedValue;
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    static bool Clears(RockHazard rock, float x, float y)
    {
        var sphere = rock.GetComponent<SphereCollider>();
        Vector3 at = rock.transform.position;
        float radius = sphere.radius * rock.transform.lossyScale.x;
        var nearest = new Vector2(Mathf.Max(0f, Mathf.Abs(at.x - x) - HalfShip.x), Mathf.Max(0f, Mathf.Abs(at.y - y) - HalfShip.y));
        return nearest.magnitude > radius;
    }

    // Block 7 starts on checkpoint 1: the ship also reappears here.
    [Test]
    public void B07_IsSafeAfterTheCheckpointThenOffersTheLaser()
    {
        WaveTrigger wave = Waves(EncounterBuilder.B07Path).Single();
        float spawnDistance = new SerializedObject(wave).FindProperty("spawnDistance").floatValue;
        Assert.GreaterOrEqual(wave.transform.position.z - spawnDistance, 35f);
        Assert.AreEqual(3, wave.Slots.Count);
        Assert.AreEqual(Phase3BBuilder.LaserUpgradePath, AssetDatabase.GetAssetPath(wave.Slots[0].drop));
        foreach (SolidHazard solid in LoadPrefab(EncounterBuilder.B07Path).GetComponentsInChildren<SolidHazard>(true))
            Assert.Greater(solid.transform.position.z, 35f, solid.name);
    }

    [Test]
    public void Hazards_AnswerContactAndMatchTheirMesh()
    {
        foreach (string path in Phase3BBuilder.OrePaths)
        {
            GameObject ore = LoadPrefab(path);
            Assert.AreEqual(Layers.Hazard, ore.layer);
            Assert.IsTrue(ore.GetComponent<SphereCollider>().isTrigger);
            Assert.IsNotNull(Ref(ore.GetComponent<RockHazard>(), "feedback"));
            var visual = (Transform)Ref(ore.GetComponent<RockHazard>(), "visual");
            float mesh = visual.GetComponent<MeshFilter>().sharedMesh.bounds.extents.magnitude / Mathf.Sqrt(3f) * visual.localScale.x;
            Assert.AreEqual(ore.GetComponent<SphereCollider>().radius, mesh, 0.2f);
        }
    }

    [Test]
    public void Build_IsByteStableAndLeavesTheGameSceneAlone()
    {
        string[] files = EncounterBuilder.GeneratedPrefabs.Append(EncounterBuilder.LabPath).ToArray();
        string[] before = files.Select(Hash).ToArray();
        EncounterBuilder.BuildAll(false);
        CollectionAssert.AreEqual(before, files.Select(Hash).ToArray());
        Assert.AreEqual(sampleBefore, Hash(SampleScene));
    }

    [Test]
    public void Lab_LinksBothBlocksAndStaysOutOfTheBuild()
    {
        Assert.IsFalse(EditorBuildSettings.scenes.Any(s => s.path == EncounterBuilder.LabPath));
        var scene = EditorSceneManager.OpenPreviewScene(EncounterBuilder.LabPath);
        try
        {
            var route = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TileCreator>(true)).Single();
            SerializedProperty slots = new SerializedObject(route).FindProperty("blocks");
            string At(int i) => AssetDatabase.GetAssetPath(slots.GetArrayElementAtIndex(i).FindPropertyRelative("block").objectReferenceValue);
            Assert.AreEqual(EncounterBuilder.B03Path, At(2));
            Assert.AreEqual(EncounterBuilder.B07Path, At(6));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
