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
        // Isolate the fake receiver from the real IShieldReceiver on PlayerHealth.
        var ship = new GameObject("Receiver");
        if (!alive) ship.AddComponent<PlayerHealth>();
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
    public void Apply_BombCallsAddBomb()
    {
        var ship = Ship();
        Assert.IsTrue(Pickup.Apply(Pickup.Kind.Bomb, 0, ship));
        Assert.AreEqual(1, ship.GetComponent<FakeShipReceiver>().bombCalls);
    }

    [Test]
    public void Apply_WithoutReceiverReturnsFalse()
    {
        var bare = new GameObject("Bare");
        spawned.Add(bare);
        Assert.IsFalse(Pickup.Apply(Pickup.Kind.Shield, 30, bare));
        Assert.IsFalse(Pickup.Apply(Pickup.Kind.Laser, 0, bare));
        Assert.IsFalse(Pickup.Apply(Pickup.Kind.Bomb, 0, bare));
    }

    [Test]
    public void Collect_OnlyOnce()
    {
        var ship = TestUtil.AliveShip();
        spawned.Add(ship);
        var health = ship.GetComponent<PlayerHealth>();
        health.TakeDamage(70, Vector3.zero);
        var pickup = Item(Pickup.Kind.Shield);
        Assert.IsTrue(pickup.Collect(ship));
        Assert.IsFalse(pickup.Collect(ship));
        Assert.IsTrue(pickup.Collected);
        Assert.AreEqual(60, health.Shield);
    }

    [Test]
    public void Restore_NotifiesHudWithoutHitOrExtraProtection()
    {
        var ship = TestUtil.AliveShip();
        spawned.Add(ship);
        var health = ship.GetComponent<PlayerHealth>();
        var settings = new UnityEditor.SerializedObject(health);
        settings.FindProperty("hitProtection").floatValue = 0f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        health.TakeDamage(40, Vector3.zero);
        int changes = 0;
        health.ShieldChanged += () => changes++;
        health.Hit += _ => Assert.Fail("Unexpected hit");
        Assert.IsFalse(health.Restore(0));
        Assert.IsFalse(health.Restore(-1));
        Assert.IsTrue(health.Restore(30));
        Assert.AreEqual(90, health.Shield);
        Assert.IsTrue(health.Restore(30));
        Assert.AreEqual(health.MaxShield, health.Shield);
        Assert.IsFalse(health.Restore(30));
        Assert.AreEqual(2, changes);
        Assert.IsFalse(health.Protected);
    }

    [Test]
    public void OnlyResetCanReviveTheShip()
    {
        var ship = TestUtil.AliveShip();
        spawned.Add(ship);
        var health = ship.GetComponent<PlayerHealth>();
        int deaths = 0;
        health.Died += () => deaths++;
        Assert.IsTrue(health.TakeDamage(100, Vector3.zero));
        Assert.IsFalse(health.Restore(30));
        Assert.IsFalse(health.TakeDamage(100, Vector3.zero));
        health.ResetShield();
        Assert.AreEqual(health.MaxShield, health.Shield);
        Assert.IsTrue(health.TakeDamage(100, Vector3.zero));
        Assert.AreEqual(2, deaths);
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

    static AudioSource ImpactSound()
    {
        foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (src.gameObject.name == "ImpactSound") return src;
        return null;
    }

    [Test]
    public void Collect_ChordIsAudibleFromTheCamera()
    {
        var pickup = Item(Pickup.Kind.Laser);
        var clip = AudioClip.Create("Chord", 441, 1, 44100, false);
        var so = new UnityEditor.SerializedObject(pickup);
        so.FindProperty("collectClip").objectReferenceValue = clip;
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // timed Destroy outside Play mode

        pickup.Collect(Ship());

        AudioSource source = ImpactSound();
        Assert.IsNotNull(source, "a fully 3D PlayClipAtPoint loses ~80 % of its gain at the camera");
        spawned.Add(source.gameObject);
        Assert.AreSame(clip, source.clip);
        Assert.Less(source.spatialBlend, 0.5f);
    }
}
