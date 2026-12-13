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

    ImpactFeedback Feedback(Component owner)
    {
        var fb = TestUtil.Awake(Add<ImpactFeedback>(new GameObject("Feedback")));
        owner.GetType().GetField("feedback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .SetValue(owner, fb);
        return fb;
    }

    RockHazard Rock()
    {
        var go = new GameObject("Rock");
        go.AddComponent<SphereCollider>();
        return Add<RockHazard>(go);
    }

    [Test]
    public void SolidHazard_DamageGivesFeedback()
    {
        var hazard = Add<SolidHazard>(new GameObject("Beam"));
        var fb = Feedback(hazard);
        Assert.IsTrue(hazard.Touch(Ship(alive: true).GetComponent<Rigidbody>()));
        Assert.AreEqual(1, fb.Hits);
    }

    [Test]
    public void SolidHazard_ProtectedShipGivesNoFeedback()
    {
        var hazard = Add<SolidHazard>(new GameObject("Beam"));
        var fb = Feedback(hazard);
        PlayerHealth ship = Ship(alive: true);
        ship.Protect(1f);
        Assert.IsFalse(hazard.Touch(ship.GetComponent<Rigidbody>()));
        Assert.AreEqual(0, fb.Hits);
    }

    [Test]
    public void SolidHazard_WithoutFeedbackStillDamages()
    {
        var hazard = Add<SolidHazard>(new GameObject("Beam"));
        PlayerHealth ship = Ship(alive: true);
        Assert.IsTrue(hazard.Touch(ship.GetComponent<Rigidbody>()));
        Assert.AreEqual(75, ship.Shield);
    }

    [Test]
    public void RockHazard_DamageGivesFeedback()
    {
        var rock = Rock();
        var fb = Feedback(rock);
        PlayerHealth ship = Ship(alive: true);
        Assert.IsTrue(rock.Touch(ship.GetComponent<Rigidbody>()));
        Assert.AreEqual(75, ship.Shield);
        Assert.AreEqual(1, fb.Hits);
    }

    [Test]
    public void RockHazard_ProtectedShipGivesNoFeedback()
    {
        var rock = Rock();
        var fb = Feedback(rock);
        PlayerHealth ship = Ship(alive: true);
        ship.Protect(1f);
        Assert.IsFalse(rock.Touch(ship.GetComponent<Rigidbody>()));
        Assert.AreEqual(0, fb.Hits);
    }

    [Test]
    public void RockHazard_WithoutFeedbackStillDamages()
    {
        var rock = Rock();
        PlayerHealth ship = Ship(alive: true);
        Assert.IsTrue(rock.Touch(ship.GetComponent<Rigidbody>()));
        Assert.AreEqual(75, ship.Shield);
    }

    [Test]
    public void RockHazard_WithoutVisualDoesNotThrow()
    {
        var rock = Rock();
        PlayerHealth ship = Ship(alive: true);
        Assert.DoesNotThrow(() => rock.Track(ship.transform));
    }

    [Test]
    public void FadePassed_ShrinksThenFinishes()
    {
        var visual = new GameObject("Visual").transform;
        spawned.Add(visual.gameObject);
        Vector3 scale = Vector3.one * 2f;
        Assert.IsFalse(HazardRules.FadePassed(visual, scale, HazardRules.FadeDistance * 0.5f));
        Assert.AreEqual(1f, visual.localScale.x, 1e-4f, "half way: SmoothStep(0.5) = 0.5");
        Assert.IsTrue(HazardRules.FadePassed(visual, scale, HazardRules.FadeDistance));
        Assert.AreEqual(0f, visual.localScale.x, 1e-4f);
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

    [Test]
    public void Arch_StopsUpdatingAfterTheFlare()
    {
        var arch = Add<CheckpointArch>(new GameObject("Arch"));
        Assert.IsTrue(arch.Cross(Ship(alive: true)));
        float crossedAt = Time.time;
        arch.Animate(crossedAt + 0.3f);
        Assert.IsTrue(arch.enabled, "still flaring half way");
        arch.Animate(crossedAt + 0.7f);
        Assert.IsFalse(arch.enabled, "final paint done: nothing left to animate");
    }
}
