using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static TestUtil;

public class LevelBlockTests
{
    readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (var go in spawned) if (go) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    GameObject Make(string name, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (!parent) spawned.Add(go);
        return go;
    }

    static void SetSlots(WaveTrigger trigger, params (EnemyHealth prefab, Vector2 position, Pickup drop)[] slots)
    {
        var so = new SerializedObject(trigger);
        SerializedProperty list = so.FindProperty("slots");
        list.arraySize = slots.Length;
        for (int i = 0; i < slots.Length; i++)
        {
            SerializedProperty slot = list.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("prefab").objectReferenceValue = slots[i].prefab;
            slot.FindPropertyRelative("position").vector2Value = slots[i].position;
            slot.FindPropertyRelative("drop").objectReferenceValue = slots[i].drop;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    EnemyHealth EnemyPrefab() => Make("EnemyPrefab").AddComponent<EnemyHealth>();

    (WaveTrigger trigger, Transform root) Armed(float z, bool mirror, params (EnemyHealth, Vector2, Pickup)[] slots)
    {
        var trigger = Make("Wave").AddComponent<WaveTrigger>();
        trigger.transform.position = new Vector3(0f, 0f, z);
        SetSlots(trigger, slots);
        Transform root = Make("TempRoot").transform;
        PlayerHealth player = TestUtil.AliveShip().GetComponent<PlayerHealth>();
        spawned.Add(player.gameObject);
        trigger.Arm(player, root, mirror);
        return (trigger, root);
    }

    [Test]
    public void Evaluate_WaitsFarAway() =>
        Assert.AreEqual(WaveTrigger.State.Waiting, WaveTrigger.Evaluate(100f, 0f, 29f, 6f));

    [Test]
    public void Evaluate_FiresAtSpawnDistance() =>
        Assert.AreEqual(WaveTrigger.State.Fired, WaveTrigger.Evaluate(100f, 71f, 29f, 6f));

    [Test]
    public void Evaluate_DiscardsWhenTooClose() =>
        Assert.AreEqual(WaveTrigger.State.Discarded, WaveTrigger.Evaluate(100f, 95f, 29f, 6f));

    [Test]
    public void Spawn_PlacesUnderTempRootAtSlot()
    {
        var (trigger, root) = Armed(60f, false, (EnemyPrefab(), new Vector2(-2.5f, 1.2f), null));
        EnemyHealth enemy = trigger.Spawn()[0];
        Assert.AreEqual(new Vector3(-2.5f, 1.2f, 60f), enemy.transform.position);
        Assert.AreEqual(root, enemy.transform.parent);
        Assert.IsNotNull(enemy.GetComponent<PassCleanup>());
    }

    [Test]
    public void Spawn_MirrorNegatesX()
    {
        var (trigger, _) = Armed(60f, true, (EnemyPrefab(), new Vector2(-2.5f, 1.2f), null));
        Assert.AreEqual(2.5f, trigger.Spawn()[0].transform.position.x, 1e-5f);
    }

    [Test]
    public void Spawn_MirrorKeepsTheClimb()
    {
        GameObject prefab = Make("ScoutPrefab");
        prefab.AddComponent<EnemyBehaviour>();
        var (trigger, _) = Armed(60f, true, (prefab.GetComponent<EnemyHealth>(), new Vector2(-3f, -2f), null));
        var so = new SerializedObject(trigger);
        SerializedProperty slot = so.FindProperty("slots").GetArrayElementAtIndex(0);
        slot.FindPropertyRelative("climb").floatValue = 4f;
        slot.FindPropertyRelative("holdSide").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        EnemyHealth enemy = trigger.Spawn()[0];
        Assert.AreEqual(3f, enemy.transform.position.x, 1e-5f);
        var behaviour = enemy.GetComponent<EnemyBehaviour>();
        Assert.AreEqual(4f, GetPrivate(behaviour, "climb"));
        Assert.AreEqual(true, GetPrivate(behaviour, "holdSide"));
    }

    // A block at Z 0 with one Sentry wave at Z 60. The floor must not be seen before the turret.
    (WaveTrigger trigger, Transform block) SentryWave(Vector2 position, bool mirror)
    {
        Transform block = Make("Block").AddComponent<LevelBlock>().transform;
        var trigger = Make("Wave", block).AddComponent<WaveTrigger>();
        trigger.transform.localPosition = Vector3.forward * 60f;
        SetSlots(trigger, (LoadPrefab(Phase2BBuilder.SentryPath).GetComponent<EnemyHealth>(), position, null));
        var so = new SerializedObject(trigger);
        so.FindProperty("sentryPad").objectReferenceValue = LoadPrefab(Phase3BBuilder.SentryPadPath);
        so.ApplyModifiedPropertiesWithoutUndo();
        PlayerHealth player = AliveShip().GetComponent<PlayerHealth>();
        spawned.Add(player.gameObject);
        trigger.Arm(player, Make("TempRoot").transform, mirror);
        return (trigger, block);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Sentry_BringsItsPadWhenThereIsNoRoad(bool mirror)
    {
        var (trigger, block) = SentryWave(new Vector2(2.8f, -1.8f), mirror);
        Assert.IsEmpty(block.GetComponentsInChildren<MeshRenderer>(true), "nothing gives the Sentry away");
        Vector3 sentry = trigger.Spawn()[0].transform.position;
        Assert.AreEqual(new Vector3(mirror ? -2.8f : 2.8f, -1.8f, 60f), sentry);
        Transform pad = trigger.transform.GetChild(0);
        Assert.Less(Vector3.Distance(sentry + Vector3.up * WaveTrigger.SentrySole, pad.position), 1e-3f);
    }

    [Test]
    public void Sentry_StandsOnTheRoadWithoutAPad()
    {
        var (trigger, block) = SentryWave(new Vector2(2.8f, -1.8f), false);
        Transform scenery = Make("Scenery", block).transform;
        foreach (float z in new[] { 55f, 65f }) Make($"Deck {z}", scenery).transform.localPosition = new Vector3(0f, -4.65f, z);
        Vector3 sentry = trigger.Spawn()[0].transform.position;
        Assert.AreEqual(-4.65f, sentry.y + WaveTrigger.SentrySole, 1e-3f);
        Assert.AreEqual(0, trigger.transform.childCount);
    }

    [Test]
    public void Sentry_KeepsItsPadAtTheEndOfARoad()
    {
        var (trigger, block) = SentryWave(new Vector2(2.8f, -1.8f), false);
        Make("Deck 1", Make("Scenery", block).transform).transform.localPosition = new Vector3(0f, -4.65f, 54.5f); // ends at 59.5
        Assert.AreEqual(-1.8f, trigger.Spawn()[0].transform.position.y, 1e-3f);
        Assert.AreEqual(1, trigger.transform.childCount);
    }

    [Test]
    public void Spawn_DropOnlyWhereConfigured()
    {
        var prize = Make("Prize").AddComponent<Pickup>();
        EnemyHealth prefab = EnemyPrefab();
        var (trigger, root) = Armed(60f, false, (prefab, new Vector2(-1f, 0f), prize), (prefab, new Vector2(1f, 0f), null));
        trigger.Spawn();
        Assert.AreEqual(1, root.GetComponentsInChildren<EnemyDrop>().Length);
    }

    [Test]
    public void Setup_MirrorsChildren()
    {
        var block = Make("Block").AddComponent<LevelBlock>();
        Transform child = Make("Rock", block.transform).transform;
        child.localPosition = new Vector3(1f, 0f, 30f);
        Quaternion original = Quaternion.Euler(0f, 30f, 0f);
        child.localRotation = original;
        GameObject ship = TestUtil.AliveShip();
        spawned.Add(ship);
        block.Setup(ship.GetComponent<PlayerHealth>(), Make("TempRoot").transform, true);
        Assert.AreEqual(new Vector3(-1f, 0f, 30f), child.localPosition);
        Assert.That(Quaternion.Angle(LevelBlock.MirrorX(original), child.localRotation), Is.LessThan(0.01f));
        Assert.That(Quaternion.Angle(Quaternion.Euler(0f, -30f, 0f), child.localRotation), Is.LessThan(0.01f));
    }

    [Test]
    public void Setup_SecondCallIsIgnored()
    {
        var block = Make("Block").AddComponent<LevelBlock>();
        Transform child = Make("Rock", block.transform).transform;
        child.localPosition = new Vector3(1f, 0f, 30f);
        PlayerHealth player = TestUtil.AliveShip().GetComponent<PlayerHealth>();
        spawned.Add(player.gameObject);
        Transform root = Make("TempRoot").transform;
        block.Setup(player, root, true);
        block.Setup(player, root, true);
        Assert.AreEqual(-1f, child.localPosition.x);
        Assert.IsTrue(block.IsSetUp);
    }

    [Test]
    public void Setup_ArmsTriggersAndTracksRocks()
    {
        var block = Make("Block").AddComponent<LevelBlock>();
        var trigger = Make("Wave", block.transform).AddComponent<WaveTrigger>();
        GameObject rockGo = Make("Rock", block.transform);
        var rock = rockGo.AddComponent<RockHazard>();
        var rockSo = new SerializedObject(rock);
        rockSo.FindProperty("visual").objectReferenceValue = rockGo.transform;
        rockSo.ApplyModifiedPropertiesWithoutUndo();
        GameObject beamGo = Make("Beam", block.transform);
        var beam = beamGo.AddComponent<SolidHazard>();

        PlayerHealth player = TestUtil.AliveShip().GetComponent<PlayerHealth>();
        spawned.Add(player.gameObject);
        block.Setup(player, Make("TempRoot").transform, false);

        Assert.IsTrue(trigger.Armed);
        Assert.AreEqual(player.transform, GetPrivate(rock, "player"));
        Assert.AreEqual(player.transform, GetPrivate(beam, "player"));
    }
}
