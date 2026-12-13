using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class EnemyDropTests
{
    readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (var go in spawned) if (go) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    GameObject Make(string name)
    {
        var go = new GameObject(name);
        spawned.Add(go);
        return go;
    }

    (EnemyDrop drop, Transform parent) Setup(Vector3 enemyAt, bool withParent = true)
    {
        var enemy = Make("Enemy").AddComponent<EnemyHealth>();
        enemy.transform.position = enemyAt;
        var prefab = Make("PickupPrefab").AddComponent<Pickup>();
        Transform parent = withParent ? Make("TempRoot").transform : null;
        Transform player = Make("Player").transform;
        return (EnemyDrop.Attach(enemy, prefab, parent, player), parent);
    }

    [Test]
    public void DropPosition_ClampsToFlightBox()
    {
        Assert.AreEqual(new Vector3(3.4f, -2.1f, 50f), EnemyDrop.DropPosition(new Vector3(9f, -5f, 50f), 0f));
    }

    [Test]
    public void DropPosition_NeverBehindPlayer()
    {
        Assert.AreEqual(15f, EnemyDrop.DropPosition(new Vector3(0f, 0f, 10f), 7f).z);
    }

    [Test]
    public void Spawn_ParentsUnderTempRoot()
    {
        var (drop, parent) = Setup(new Vector3(1f, 1f, 30f));
        Pickup item = drop.Spawn();
        spawned.Add(item.gameObject);
        Assert.AreEqual(parent, item.transform.parent);
        Assert.AreEqual(EnemyDrop.DropPosition(new Vector3(1f, 1f, 30f), 0f), item.transform.position);
        Assert.IsFalse(item.Collected);
    }

    [Test]
    public void Spawn_OnlyOnce()
    {
        var (drop, parent) = Setup(new Vector3(0f, 0f, 30f));
        drop.Spawn();
        Assert.IsNull(drop.Spawn());
        Assert.AreEqual(1, parent.childCount);
    }

    [Test]
    public void Drop_NoParentFallsBackToSceneRoot()
    {
        var (drop, _) = Setup(new Vector3(0f, 0f, 30f), withParent: false);
        Pickup item = drop.Spawn();
        spawned.Add(item.gameObject);
        Assert.IsNull(item.transform.parent);
    }

    [Test]
    public void PassCleanup_DestroyThreshold()
    {
        Assert.IsTrue(PassCleanup.ShouldDestroy(2.01f));
        Assert.IsFalse(PassCleanup.ShouldDestroy(1.9f));
    }

    [Test]
    public void SetShotParent_IsUsedByShots()
    {
        var enemy = Make("Scout").AddComponent<EnemyBehaviour>();
        Transform root = Make("TempRoot").transform;
        enemy.SetShotParent(root);
        Assert.AreEqual(root, new SerializedObject(enemy).FindProperty("shotParent").objectReferenceValue);
    }
}
