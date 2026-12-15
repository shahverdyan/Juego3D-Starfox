using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TestUtil;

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
    public void Gate_KeepsTheVolumesOfTheOriginal()
    {
        string[] Volumes(string path) => LoadPrefab(path).GetComponentsInChildren<SolidHazard>(true).OrderBy(s => s.name)
            .Select(s => $"{s.name} {s.transform.position} {s.GetComponent<BoxCollider>().size} {s.gameObject.layer}").ToArray();
        CollectionAssert.AreEqual(Volumes(Phase3BBuilder.GateHighPath), Volumes(EncounterBuilder.GateHighPath));
        Assert.AreEqual(2, LoadPrefab(EncounterBuilder.GateHighPath).GetComponentsInChildren<Collider>(true).Length);
    }

    [Test]
    public void Hazards_AnswerContactAndMatchTheirMesh()
    {
        foreach (string path in EncounterBuilder.OrePaths)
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
