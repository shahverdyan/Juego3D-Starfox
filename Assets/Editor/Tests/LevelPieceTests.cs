using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class LevelPieceTests
{
    readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (var go in spawned) if (go) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    T Add<T>(GameObject go) where T : Component { spawned.Add(go); return go.AddComponent<T>(); }

    PlayerHealth Ship(bool alive)
    {
        var go = alive ? TestUtil.AliveShip() : new GameObject("DeadShip");
        spawned.Add(go);
        go.AddComponent<Rigidbody>().isKinematic = true;
        // No ?? on Unity objects: a missing component is a fake null.
        var health = go.GetComponent<PlayerHealth>();
        return health ? health : go.AddComponent<PlayerHealth>();
    }

    [Test]
    public void SolidHazard_DamagesLivingPlayer()
    {
        var hazard = Add<SolidHazard>(new GameObject("Beam"));
        PlayerHealth ship = Ship(alive: true);
        Assert.IsTrue(hazard.Touch(ship.GetComponent<Rigidbody>()));
        Assert.AreEqual(75, ship.Shield);
    }

    [Test]
    public void SolidHazard_IgnoresNonPlayer()
    {
        var hazard = Add<SolidHazard>(new GameObject("Beam"));
        var other = Add<Rigidbody>(new GameObject("Rock"));
        Assert.IsFalse(hazard.Touch(other));
    }

    [Test]
    public void Arch_ConfigureSetsIndex()
    {
        var arch = Add<CheckpointArch>(new GameObject("Arch"));
        arch.Configure(2);
        Assert.AreEqual(2, arch.Index);
    }

    [Test]
    public void Arch_CrossedFiresOnce()
    {
        var arch = Add<CheckpointArch>(new GameObject("Arch"));
        arch.Configure(2);
        var received = new List<int>();
        arch.Crossed += received.Add;
        PlayerHealth ship = Ship(alive: true);
        Assert.IsTrue(arch.Cross(ship));
        Assert.IsFalse(arch.Cross(ship));
        CollectionAssert.AreEqual(new[] { 2 }, received);
    }

    [Test]
    public void Arch_IgnoresDestroyedPlayer()
    {
        var arch = Add<CheckpointArch>(new GameObject("Arch"));
        arch.Configure(1);
        var received = new List<int>();
        arch.Crossed += received.Add;
        Assert.IsFalse(arch.Cross(Ship(alive: false)));
        Assert.IsEmpty(received);
        Assert.IsTrue(arch.Cross(Ship(alive: true)));
        CollectionAssert.AreEqual(new[] { 1 }, received);
    }
}
