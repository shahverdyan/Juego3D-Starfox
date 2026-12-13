using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PickupTests
{
    readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (var go in spawned) if (go) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    GameObject Ship(bool alive = true)
    {
        GameObject ship;
        if (alive) ship = TestUtil.AliveShip();
        else { ship = new GameObject("DeadShip"); ship.AddComponent<PlayerHealth>(); }
        spawned.Add(ship);
        ship.AddComponent<FakeShipReceiver>();
        return ship;
    }

    Pickup Item(Pickup.Kind kind)
    {
        var go = new GameObject("Pickup");
        spawned.Add(go);
        var pickup = go.AddComponent<Pickup>();
        var so = new UnityEditor.SerializedObject(pickup);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.FindProperty("amount").intValue = 30;
        so.ApplyModifiedPropertiesWithoutUndo();
        return pickup;
    }

    [Test]
    public void Apply_ShieldCallsRestoreWithAmount()
    {
        var ship = Ship();
        Assert.IsTrue(Pickup.Apply(Pickup.Kind.Shield, 30, ship));
        var fake = ship.GetComponent<FakeShipReceiver>();
        Assert.AreEqual(1, fake.restoreCalls);
        Assert.AreEqual(30, fake.lastAmount);
    }

    [Test]
    public void Apply_LaserCallsUpgrade()
    {
        var ship = Ship();
        Assert.IsTrue(Pickup.Apply(Pickup.Kind.Laser, 0, ship));
        Assert.AreEqual(1, ship.GetComponent<FakeShipReceiver>().upgradeCalls);
    }

    [Test]
    public void Apply_WithoutReceiverReturnsFalse()
    {
        var bare = TestUtil.AliveShip("Bare");
        spawned.Add(bare);
        Assert.IsFalse(Pickup.Apply(Pickup.Kind.Shield, 30, bare));
        Assert.IsFalse(Pickup.Apply(Pickup.Kind.Laser, 0, bare));
        Assert.IsFalse(Pickup.Apply(Pickup.Kind.Bomb, 0, bare));
    }

    [Test]
    public void Collect_OnlyOnce()
    {
        var ship = Ship();
        var pickup = Item(Pickup.Kind.Shield);
        Assert.IsTrue(pickup.Collect(ship));
        Assert.IsFalse(pickup.Collect(ship));
        Assert.IsTrue(pickup.Collected);
        Assert.AreEqual(1, ship.GetComponent<FakeShipReceiver>().restoreCalls);
    }

    [Test]
    public void Collect_IgnoredWhenPlayerDestroyed()
    {
        var ship = Ship(alive: false);
        var pickup = Item(Pickup.Kind.Shield);
        Assert.IsFalse(pickup.Collect(ship));
        Assert.IsFalse(pickup.Collected);
        Assert.AreEqual(0, ship.GetComponent<FakeShipReceiver>().restoreCalls);
    }

    [Test]
    public void Collect_DisablesCollider()
    {
        var pickup = Item(Pickup.Kind.Laser);
        pickup.Collect(Ship());
        Assert.IsFalse(pickup.GetComponent<SphereCollider>().enabled);
    }

    [Test]
    public void Collect_WithoutEffectStillCollects()
    {
        var ship = Ship();
        ship.GetComponent<FakeShipReceiver>().result = false;
        var pickup = Item(Pickup.Kind.Shield);
        Assert.IsFalse(pickup.Collect(ship));
        Assert.IsTrue(pickup.Collected);
    }
}
