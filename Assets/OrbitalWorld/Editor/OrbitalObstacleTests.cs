using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public class OrbitalObstacleTests
{
    GameObject ship;
    LevelBlock block;
    OrbitalObstacleMotion.Settings settings;

    [SetUp]
    public void Open()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        try
        {
            var route = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TileCreator>(true)).Single();
            settings = (OrbitalObstacleMotion.Settings)new SerializedObject(route).FindProperty("obstacles").boxedValue;
            Assert.IsTrue(settings.alloy && settings.shutter);
            Assert.AreEqual(3, settings.meteors.Distinct().Count());
            Assert.IsTrue(settings.meteors.All(mesh => mesh));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        ship = new GameObject("Test pilot", typeof(PlayerHealth), typeof(Rigidbody));
        ship.GetComponent<Rigidbody>().isKinematic = true;
    }

    [TearDown]
    public void Close()
    {
        if (block) Object.DestroyImmediate(block.gameObject);
        if (ship) Object.DestroyImmediate(ship);
    }

    void Place(string path, float origin, float distance, bool mirror = false)
    {
        if (block) Object.DestroyImmediate(block.gameObject);
        ship.transform.position = Vector3.forward * (origin + distance);
        var player = ship.GetComponent<PlayerHealth>();
        block = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),
            Vector3.forward * origin, Quaternion.identity).GetComponent<LevelBlock>();
        block.Setup(player, ship.transform, mirror);
        Physics.SyncTransforms();
        OrbitalObstacleMotion.Install(block, player, settings);
        Physics.SyncTransforms();
    }

    [TestCase(Phase3BBuilder.BlockGatePath, 900)]
    [TestCase(EncounterBuilder.B07Path, 900)]
    [TestCase("Assets/OrbitalPreview/Generated/Launch.prefab", 0)]
    public void MovingOpeningKeepsItsHeightAndOuterFrame(string path, int origin)
    {
        float min = 10, max = -10;
        for (int step = 0; step < 9; step++)
        {
            Place(path, origin, step * 5);
            var solids = block.GetComponentsInChildren<SolidHazard>();
            var bottom = solids.First(h => h.name == "BeamBottom");
            var top = bottom.transform.parent.Find("BeamTop");
            var a = bottom.GetComponent<BoxCollider>();
            var b = top.GetComponent<BoxCollider>();
            Assert.AreEqual(-3.2f, a.bounds.min.y, .002f);
            Assert.AreEqual(3.2f, b.bounds.max.y, .002f);
            Assert.AreEqual(2.2f, b.bounds.min.y - a.bounds.max.y, .002f);
            min = Mathf.Min(min, a.bounds.max.y);
            max = Mathf.Max(max, a.bounds.max.y);
            foreach (var blade in new[] {a, b})
            {
                var panel = blade.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled);
                Assert.AreEqual(blade.bounds.size.y, panel.bounds.size.y, .002f);
                Assert.AreEqual(blade.bounds.center.y, panel.bounds.center.y, .002f);
                Assert.IsTrue(blade.isTrigger && blade.attachedRigidbody.isKinematic);
            }
            foreach (var pillar in solids.Where(s => s.name.StartsWith("Pillar")))
                Assert.IsNull(pillar.GetComponent<Rigidbody>());
        }
        Assert.Greater(max - min, 2.5f);
    }

    [Test]
    public void MovingPanelsClearTheCameraAfterB07()
    {
        Place(EncounterBuilder.B07Path, 900, 135 + HazardRules.FadeDistance * .5f);
        foreach (var beam in block.GetComponentsInChildren<SolidHazard>())
        {
            var panel = beam.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled);
            Assert.AreEqual(10f, panel.bounds.size.x, .01f);
            Assert.AreEqual(3.2f, Mathf.Max(panel.bounds.max.y, -panel.bounds.min.y), .01f);
        }
        Place(EncounterBuilder.B07Path, 900, 135 + HazardRules.FadeDistance + .1f);
        var panels = block.GetComponentsInChildren<SolidHazard>()
            .SelectMany(h => h.GetComponentsInChildren<MeshRenderer>()).Where(m => m.enabled).ToArray();
        Assert.AreEqual(2, panels.Length);
        foreach (var panel in panels) Assert.AreEqual(Vector3.zero, panel.transform.localScale);
    }

    [TestCase(1, 4)]
    [TestCase(2, 4)]
    [TestCase(3, 16)]
    [TestCase(4, 6)]
    [TestCase(5, 8)]
    [TestCase(6, 6)]
    [TestCase(14, 12)]
    public void LiveMeteorFieldsMixSizesAndKeepSeparateColliders(int number, int count)
    {
        string path = number switch
        {
            1 => "Assets/OrbitalPreview/Generated/Launch.prefab",
            2 => "Assets/OrbitalPreview/Generated/Collector.prefab",
            _ => EncounterBuilder.BlockPath(number)
        };
        float origin = (number - 1) * LevelBlock.Length;
        // A full drift cycle on approach, including both ends of the flight corridor.
        for (int z = -60; z <= 0; z += 3)
        {
            Place(path, origin, z);
            var rocks = block.GetComponentsInChildren<RockHazard>();
            Assert.AreEqual(count, rocks.Length);
            var spheres = rocks.Select(r => r.GetComponent<SphereCollider>()).ToArray();
            Assert.Less(spheres.Min(s => s.bounds.extents.x), .9f);
            Assert.Greater(spheres.Max(s => s.bounds.extents.x), 1.15f);
            for (int i = 0; i < count; i++)
            {
                var sphere = spheres[i];
                float radius = sphere.bounds.extents.x;
                Assert.AreEqual(radius > 1.12f ? 7 : 6, rocks[i].HitsLeft);
                var model = sphere.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled);
                Assert.AreEqual(radius, model.transform.lossyScale.x, .002f);
                for (int j = 0; j < i; j++)
                    Assert.Greater(Vector3.Distance(sphere.bounds.center, spheres[j].bounds.center),
                        radius + spheres[j].bounds.extents.x, $"Rocks {i} and {j} at {z}");
            }
        }
    }

    [TestCase(300, true)]
    [TestCase(600, false)]
    [TestCase(1350, false)]
    [TestCase(2250, false)]
    public void MeteorRowsKeepAnEscapeLaneAndRepeatAfterReload(int origin, bool mirror)
    {
        Vector3[] start = null;
        float[] left = Enumerable.Repeat(float.PositiveInfinity, 12).ToArray();
        float[] right = Enumerable.Repeat(float.NegativeInfinity, 12).ToArray();
        // Include the approach from the preceding block so even the slowest meteor
        // completes a cycle. Measure the span, independent of its initial phase.
        foreach (float z in new[] {-35, -30, -25, -20, -15, -10, -5, 0, 5, 10, 15, 20, 25, -35})
        {
            Place(Phase3BBuilder.BlockRocksPath, origin, z, mirror);
            var rocks = block.GetComponentsInChildren<RockHazard>().Select(r => r.GetComponent<SphereCollider>()).ToArray();
            Assert.AreEqual(12, rocks.Length);
            var positions = rocks.Select(r => r.bounds.center).ToArray();
            if (start == null) start = positions;
            else if (z == -35) CollectionAssert.AreEqual(start, positions);
            for (int i = 0; i < rocks.Length; i++)
            {
                var sphere = rocks[i];
                var model = sphere.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled);
                Assert.AreEqual(sphere.bounds.extents.x, model.transform.lossyScale.x, .002f);
                Assert.IsTrue(sphere.attachedRigidbody.isKinematic);
                left[i] = Mathf.Min(left[i], positions[i].x);
                right[i] = Mathf.Max(right[i], positions[i].x);
                int row = Mathf.RoundToInt((positions[i].z - origin - 25f) / 15f);
                float safeX = (row % 2 == 0 ? 3.2f : -3.2f) * (mirror ? -1 : 1);
                Assert.Greater(Mathf.Abs(positions[i].x - safeX), sphere.bounds.extents.x + .5f);
                for (int j = 0; j < i; j++)
                    Assert.Greater(Vector3.Distance(positions[i], positions[j]), sphere.bounds.extents.x + rocks[j].bounds.extents.x);
            }
            Assert.Greater(rocks.Max(r => r.radius) - rocks.Min(r => r.radius), .15f);
        }
        var spans = right.Zip(left, (r, l) => r - l).ToArray();
        Assert.Greater(spans.Min(), .4f);
        Assert.Greater(spans.Max(), 1.4f);
    }
}
