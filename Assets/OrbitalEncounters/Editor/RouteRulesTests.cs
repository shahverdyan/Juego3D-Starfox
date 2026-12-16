using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TestUtil;
using Object = UnityEngine.Object;

// Placement rules of the encounters against the scenery that A links in SampleScene: if a tunnel or a ring moves,
// the failing test names the block. All distances are route Z (block n starts at 150 * (n - 1)).
public class RouteRulesTests
{
    public const float ReachX = 4f, ReachY = 2.5f; // flight limits
    static readonly Vector2 HalfShip = new Vector2(0.37f, 0.16f); // half of the ship's box
    const float Spawn = 29f;       // a wave appears this far ahead of the ship
    const float ScoutTravel = 20f; // how far a Scout advances while it flies its path
    const float ScoutDip = 2.5f;   // it first drifts back about 1.6 u, plus half of its body

    const string SampleScene = "Assets/Scenes/SampleScene.unity";
    static int[] Numbers => EncounterBuilder.Numbers;

    GameObject[] route;         // block prefab of every stretch: ours, or the one linked in the game
    OrbitalSection[] scenery;

    [OneTimeSetUp]
    public void BuildOnce()
    {
        EncounterBuilder.BuildAll(false);
        InRoute(SampleScene, creator =>
        {
            SerializedProperty slots = new SerializedObject(creator).FindProperty("blocks");
            route = Enumerable.Range(0, creator.Count).Select(i => Numbers.Contains(i + 1)
                ? LoadPrefab(EncounterBuilder.BlockPath(i + 1))
                : ((LevelBlock)slots.GetArrayElementAtIndex(i).FindPropertyRelative("block").objectReferenceValue).gameObject).ToArray();
            scenery = Enumerable.Range(0, creator.Count).Select(creator.SceneryAt).ToArray();
        });
    }

    static void InRoute(string path, System.Action<TileCreator> read)
    {
        var scene = EditorSceneManager.OpenPreviewScene(path);
        try { read(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TileCreator>(true)).Single()); }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    static float Start(int number) => (number - 1) * LevelBlock.Length;
    static EnemyBehaviour.Mode Kind(WaveTrigger.Slot s) => s.prefab.GetComponent<EnemyBehaviour>().Kind;
    static bool IsScout(WaveTrigger.Slot s) => Kind(s) == EnemyBehaviour.Mode.Scout;

    // Waves in order, with their route Z.
    static List<(float z, WaveTrigger.Slot[] slots)> Waves(GameObject block, int number) =>
        block.GetComponentsInChildren<WaveTrigger>(true).OrderBy(w => w.transform.position.z)
            .Select(w => (Start(number) + w.transform.position.z, w.Slots.ToArray())).ToList();

    List<(float z, WaveTrigger.Slot[] slots)> Waves(int number) => Waves(route[number - 1], number);

    IEnumerable<float> Ore(int number) => route[number - 1].GetComponentsInChildren<RockHazard>(true).Select(r => Start(number) + r.transform.position.z);

    IEnumerable<float> Gates(int number) => route[number - 1].GetComponentsInChildren<SolidHazard>(true)
        .Where(s => s.name == "BeamBottom").Select(s => Start(number) + s.transform.position.z);

    Vector2 Tunnel(int number)
    {
        OrbitalSection section = scenery[number - 1];
        if (!section || !section.HasGallery) return Vector2.zero;
        return new SerializedObject(section).FindProperty("gallery").vector2Value + Vector2.one * Start(number);
    }

    IEnumerable<float> Rings(int number) => !scenery[number - 1] ? Enumerable.Empty<float>() :
        scenery[number - 1].GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("Clutch"))
            .Select(t => Start(number) + t.position.z);

    IEnumerable<int> WithNext(int number) => new[] { number, number + 1 }.Where(n => n <= route.Length);

    [TestCase(3, 2, 0, 0)]
    [TestCase(4, 2, 2, 0)]
    [TestCase(5, 4, 1, 0)]
    [TestCase(6, 2, 0, 1)]
    [TestCase(7, 3, 0, 0)]
    [TestCase(8, 3, 1, 0)]
    [TestCase(9, 4, 2, 0)]
    [TestCase(10, 3, 0, 2)]
    [TestCase(11, 5, 0, 2)]
    [TestCase(12, 3, 2, 0)]
    [TestCase(13, 2, 0, 1)]
    [TestCase(14, 2, 2, 0)]
    [TestCase(15, 5, 1, 2)]
    [TestCase(16, 4, 1, 1)]
    public void HasItsPlannedEnemies(int number, int scouts, int sentries, int chargers)
    {
        EnemyBehaviour.Mode[] kinds = Waves(LoadPrefab(EncounterBuilder.BlockPath(number)), number).SelectMany(w => w.slots).Select(Kind).ToArray();
        Assert.AreEqual(scouts, kinds.Count(k => k == EnemyBehaviour.Mode.Scout), "Scouts");
        Assert.AreEqual(sentries, kinds.Count(k => k == EnemyBehaviour.Mode.Sentry), "Sentries");
        Assert.AreEqual(chargers, kinds.Count(k => k == EnemyBehaviour.Mode.Charger), "Chargers");
    }

    [Test]
    public void TheRouteHasSeventyOneEnemies()
    {
        var kinds = new List<EnemyBehaviour.Mode>();
        InRoute(EncounterBuilder.LabPath, creator =>
        {
            SerializedProperty slots = new SerializedObject(creator).FindProperty("blocks");
            Assert.AreEqual(16, slots.arraySize);
            for (int i = 0; i < slots.arraySize; i++)
            {
                var block = (LevelBlock)slots.GetArrayElementAtIndex(i).FindPropertyRelative("block").objectReferenceValue;
                kinds.AddRange(Waves(block.gameObject, i + 1).SelectMany(w => w.slots).Select(Kind));
            }
        });
        Assert.AreEqual(50, kinds.Count(k => k == EnemyBehaviour.Mode.Scout), "Scouts");
        Assert.AreEqual(12, kinds.Count(k => k == EnemyBehaviour.Mode.Sentry), "Sentries");
        Assert.AreEqual(9, kinds.Count(k => k == EnemyBehaviour.Mode.Charger), "Chargers");
    }

    [Test]
    public void LightGalleryChargesAreStaggeredBeforeTheExitGate()
    {
        var charges = Waves(10).Where(w => w.slots.Any(s => Kind(s) == EnemyBehaviour.Mode.Charger)).ToArray();
        var tunnel = Tunnel(10);
        Assert.AreEqual(2, charges.Length);
        Assert.Greater(charges[0].z - Spawn, tunnel.x);
        Assert.GreaterOrEqual(charges[1].z - charges[0].z, 20f);
        Assert.Less(charges[1].z, tunnel.y);
        Assert.GreaterOrEqual(Gates(10).Max() - charges[1].z, 25f);
    }

    // Blocks 7 and 13 start on a checkpoint: the ship also reappears there, without the laser upgrade.
    [TestCase(7)]
    [TestCase(13)]
    public void CheckpointsStartSafeAndGiveTheLaserBack(int number)
    {
        var waves = Waves(LoadPrefab(EncounterBuilder.BlockPath(number)), number);
        Assert.GreaterOrEqual(waves[0].z - Spawn, Start(number) + 35f);
        Assert.IsTrue(waves[0].slots.Any(s => AssetDatabase.GetAssetPath(s.drop) == Phase3BBuilder.LaserUpgradePath), "laser");
        Assert.IsFalse(Ore(number).Concat(Gates(number)).Any(h => h < Start(number) + 35f), "hazard");
    }

    // RunController deletes whatever is alive at Z 2400, so everything must be behind the ship by then.
    [Test]
    public void TheArenaStartsEmpty()
    {
        foreach (var (z, slots) in Waves(LoadPrefab(EncounterBuilder.BlockPath(16)), 16))
            Assert.Less(z + (slots.Any(IsScout) ? ScoutTravel + 1f : 2f), Start(17), $"wave {z - Start(16)}");
    }

    // B07 was played and approved with its patrol inside the gallery, so tunnels and rings are not checked there.
    [Test]
    public void ScoutsFlyInTheOpen([ValueSource(nameof(Numbers))] int number)
    {
        foreach (var (z, slots) in Waves(number).Where(w => w.slots.Any(IsScout)))
        {
            float from = z - ScoutDip, end = z + ScoutTravel;
            string wave = $"B{number:D2}, wave {z - Start(number)}: ";
            foreach (int n in WithNext(number))
            {
                Assert.IsFalse(Ore(n).Any(o => o >= from && o <= end), wave + "ore in the way");
                Assert.IsFalse(Gates(n).Any(g => g >= z - ScoutTravel && g <= end), wave + "gate in the way");
                foreach (WaveTrigger.Slot s in slots.Where(IsScout))
                {
                    if (s.holdSide) Assert.LessOrEqual(Mathf.Abs(s.position.x), 3f, wave + "vertical Scout too close to the wall");
                    else if (number != 7)
                    {
                        Vector2 tunnel = Tunnel(n);
                        Assert.IsFalse(tunnel.x < end && tunnel.y > from, wave + $"tunnel in B{n:D2}");
                        Assert.IsFalse(Rings(n).Any(r => r >= from && r <= end), wave + $"ring in B{n:D2}");
                    }
                }
            }
        }
    }

    // Both appear at the same Z, and a Scout drifts back a little before it pulls ahead (EnemyBehaviour.HoldZ), so
    // one that starts next to the turret would come out through it.
    [Test]
    public void ScoutsStayClearOfTheirSentry([ValueSource(nameof(Numbers))] int number)
    {
        const float dt = 0.02f, shipSpeed = 10f, crossTime = 3f;
        foreach (var (z, slots) in Waves(number))
        foreach (WaveTrigger.Slot scout in slots.Where(IsScout))
        foreach (WaveTrigger.Slot sentry in slots.Where(s => Kind(s) == EnemyBehaviour.Mode.Sentry))
        {
            float ahead = Spawn, rate = 0f;
            for (float t = 0f; t <= crossTime; t += dt)
            {
                Vector2 at = EnemyBehaviour.ScoutPosition(scout.position, scout.climb, scout.holdSide,
                    EnemyBehaviour.DefaultCrossWidth, EnemyBehaviour.ScoutLegs * t / crossTime);
                Bounds a = Box(scout.prefab, new Vector3(at.x, at.y, shipSpeed * t + ahead - Spawn));
                // Its planned height, and the lower one it takes when there is a road.
                Assert.IsFalse(a.Intersects(Box(sentry.prefab, sentry.position)) ||
                    a.Intersects(Box(sentry.prefab, new Vector3(sentry.position.x, -4.65f - WaveTrigger.SentrySole, 0f))), $"B{number:D2}, wave {z - Start(number)}: overlap at {t:0.00} s");
                ahead = Mathf.SmoothDamp(ahead, 18f, ref rate, 0.5f, Mathf.Infinity, dt);
            }
        }
    }

    static Bounds Box(EnemyHealth prefab, Vector3 at)
    {
        var box = prefab.GetComponent<BoxCollider>();
        return new Bounds(at + box.center, box.size);
    }

    // Rings are found by the name of their model. If it changes, ScoutsFlyInTheOpen would stop checking them in silence.
    [Test]
    public void FoundryRingsAreStillFound()
    {
        int[] foundries = Enumerable.Range(1, scenery.Length).Where(n => scenery[n - 1] && scenery[n - 1].name == "Foundry").ToArray();
        Assert.IsNotEmpty(foundries, "no Foundry in the route: update this test and Rings()");
        foreach (int n in foundries) Assert.AreEqual(2, Rings(n).Count(), $"rings in B{n:D2}: was the Clutch model renamed? Update Rings()");
    }

    // With the real scenery, every Sentry stands on the road or on the pad that its wave brings.
    [Test]
    public void EverySentryHasAFloor([ValueSource(nameof(Numbers))] int number)
    {
        GameObject block = Object.Instantiate(route[number - 1], Vector3.forward * Start(number), Quaternion.identity);
        GameObject ship = AliveShip(), temporary = new GameObject("Temporary");
        try
        {
            if (scenery[number - 1]) Object.Instantiate(scenery[number - 1], block.transform, false);
            block.GetComponent<LevelBlock>().Setup(ship.GetComponent<PlayerHealth>(), temporary.transform, false);
            foreach (WaveTrigger wave in block.GetComponentsInChildren<WaveTrigger>())
            foreach (EnemyHealth enemy in wave.Spawn().Where(e => e.GetComponent<EnemyBehaviour>().Kind == EnemyBehaviour.Mode.Sentry))
            {
                Vector3 sole = enemy.transform.position + Vector3.up * WaveTrigger.SentrySole;
                bool pad = wave.transform.Cast<Transform>().Any(p => Vector3.Distance(p.position, sole) < 0.01f);
                bool road = block.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("Deck") &&
                    Mathf.Abs(t.position.z - sole.z) <= 5f && Mathf.Abs(t.position.y - sole.y) < 0.01f);
                Assert.IsTrue(pad ^ road, $"B{number:D2}, {wave.name}: pad {pad}, road {road}");
                TestContext.WriteLine($"B{number:D2} {wave.name}: {(pad ? "pad" : "road")}");
            }
        }
        finally
        {
            Object.DestroyImmediate(block);
            Object.DestroyImmediate(ship);
            Object.DestroyImmediate(temporary);
        }
    }

    [Test]
    public void GatesStayOutOfTunnels([ValueSource(nameof(Numbers))] int number)
    {
        Vector2 tunnel = Tunnel(number);
        foreach (float gate in Gates(number))
            Assert.IsFalse(gate > tunnel.x && gate < tunnel.y, $"B{number:D2}, gate {gate - Start(number)}");
    }

    [Test]
    public void SentriesAreInView([ValueSource(nameof(Numbers))] int number)
    {
        foreach (var (z, slots) in Waves(number).Where(w => w.slots.Any(s => Kind(s) == EnemyBehaviour.Mode.Sentry)))
        foreach (int n in new[] { number - 1, number })
            Assert.IsFalse(Ore(n).Any(o => o > z - Spawn && o < z), $"B{number:D2}, wave {z - Start(number)}: ore hides the Sentry");
    }

    [Test]
    public void OreRowsKeepALane([ValueSource(nameof(Numbers))] int number)
    {
        foreach (var lane in OpenLanes(EncounterBuilder.BlockPath(number), (int)Start(number), false))
            Assert.GreaterOrEqual(lane.Value.Count, 11, $"B{number:D2}, row {lane.Key}: free tenths"); // 1 u of free centre positions
    }

    [Test]
    public void NeverMoreThanFiveEnemies()
    {
        var alive = Enumerable.Range(1, route.Length).SelectMany(Waves).SelectMany(w => w.slots
            .Select(s => (from: w.z - Spawn, to: w.z + (IsScout(s) ? ScoutTravel + 1f : 2f)))).ToArray();
        // The stretches that still hold a template of phase 3 are not ours to balance.
        foreach (int number in Numbers)
        for (float ship = Start(number); ship < Start(number + 1); ship++)
            Assert.LessOrEqual(alive.Count(e => e.from <= ship && ship <= e.to), 5, $"B{number:D2}, ship at {ship - Start(number)}");
    }

    // Each wave flies its own pattern. B03 was approved before this rule.
    [Test]
    public void ConsecutiveScoutWavesDiffer()
    {
        string last = null;
        foreach (int number in Numbers.Where(n => n != 3))
        foreach (var (z, slots) in Waves(number).Where(w => w.slots.Any(IsScout)))
        {
            string pattern = string.Join(" ", slots.Where(IsScout).Select(s =>
                (s.holdSide ? "vertical" : s.climb != 0f ? "diagonal" : "level") + (s.position.x < 0f ? "L" : "R")).OrderBy(p => p));
            Assert.AreNotEqual(last, pattern, $"B{number:D2}, wave {z - Start(number)}");
            last = pattern;
        }
    }

    // ---------- Shared with EncounterBuilderTests ----------

    // Free centre positions (tenths of a unit in X) of each ore row, clear at any height during the whole approach. The
    // route resizes the ore and sweeps it across the lane (OrbitalObstacleMotion).
    public static Dictionary<int, HashSet<int>> OpenLanes(string path, int origin, bool mirror)
    {
        OrbitalObstacleMotion.Settings settings = null;
        InRoute(SampleScene, r => settings = (OrbitalObstacleMotion.Settings)new SerializedObject(r).FindProperty("obstacles").boxedValue);
        GameObject prefab = LoadPrefab(path);
        var open = new Dictionary<int, HashSet<int>>();
        if (!prefab.GetComponentInChildren<RockHazard>(true)) return open;
        var ship = new GameObject("Pilot", typeof(PlayerHealth), typeof(Rigidbody));
        ship.GetComponent<Rigidbody>().isKinematic = true;
        try
        {
            for (int distance = -60; distance <= 90; distance += 2)
            {
                ship.transform.position = Vector3.forward * (origin + distance);
                Physics.SyncTransforms();
                GameObject block = Object.Instantiate(prefab, Vector3.forward * origin, Quaternion.identity);
                try
                {
                    var player = ship.GetComponent<PlayerHealth>();
                    block.GetComponent<LevelBlock>().Setup(player, ship.transform, mirror);
                    OrbitalObstacleMotion.Install(block.GetComponent<LevelBlock>(), player, settings);
                    foreach (var row in block.GetComponentsInChildren<RockHazard>().GroupBy(r => r.name[3] - '0')) // Ore{row}{letter}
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
        return open;
    }

    public static bool Clears(RockHazard rock, float x, float y)
    {
        var sphere = rock.GetComponent<SphereCollider>();
        Vector3 at = rock.transform.position;
        float radius = sphere.radius * rock.transform.lossyScale.x;
        var nearest = new Vector2(Mathf.Max(0f, Mathf.Abs(at.x - x) - HalfShip.x), Mathf.Max(0f, Mathf.Abs(at.y - y) - HalfShip.y));
        return nearest.magnitude > radius;
    }
}
