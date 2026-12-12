using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class EnemyShotTests
{
    const int PlayerLayer = 6, HazardLayer = 7, EnemyLayer = 8;
    readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (var go in spawned) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    GameObject Box(string name, Vector3 position, Vector3 size, int layer)
    {
        var go = new GameObject(name) { layer = layer };
        go.transform.position = position;
        go.AddComponent<BoxCollider>().size = size;
        spawned.Add(go);
        return go;
    }

    // Shot at the origin travelling along +Z.
    EnemyShot Shot(float speed)
    {
        var go = new GameObject("Shot");
        spawned.Add(go);
        var shot = go.AddComponent<EnemyShot>();
        shot.Launch(Vector3.forward, speed, 10);
        Physics.SyncTransforms();
        return shot;
    }

    [Test]
    public void Shot_HitsPlayerLayer()
    {
        var player = Box("Player", new Vector3(0, 0, 1), Vector3.one * 0.5f, PlayerLayer);
        Assert.AreEqual(player.GetComponent<Collider>(), Shot(60f).Step(0.02f));
    }

    [Test]
    public void Shot_SweepDoesNotTunnel()
    {
        var thin = Box("Thin", new Vector3(0, 0, 3), new Vector3(1, 1, 0.1f), PlayerLayer);
        Assert.AreEqual(thin.GetComponent<Collider>(), Shot(60f).Step(0.1f));
    }

    [Test]
    public void Shot_BlockedByHazard()
    {
        var rock = Box("Rock", new Vector3(0, 0, 2), Vector3.one, HazardLayer);
        Box("Player", new Vector3(0, 0, 4), Vector3.one, PlayerLayer);
        Assert.AreEqual(rock.GetComponent<Collider>(), Shot(60f).Step(0.1f));
    }

    [Test]
    public void Shot_IgnoresEnemyLayer()
    {
        Box("Enemy", new Vector3(0, 0, 2), Vector3.one, EnemyLayer);
        Assert.IsNull(Shot(60f).Step(0.1f));
    }

    [Test]
    public void Shot_ExpiresAfterLifetime()
    {
        var shot = Shot(1f);
        for (int i = 0; i < 40 && !shot.Finished; i++) shot.Step(0.1f);
        Assert.IsTrue(shot.Finished);
    }
}
