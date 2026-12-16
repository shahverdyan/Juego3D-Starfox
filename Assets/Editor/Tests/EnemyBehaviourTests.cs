using NUnit.Framework;
using UnityEngine;

public class EnemyBehaviourTests
{
    [Test]
    public void CrossEndX_GoesToOppositeSide()
    {
        Assert.AreEqual(-6f, EnemyBehaviour.CrossEndX(2.5f, 6f));
        Assert.AreEqual(6f, EnemyBehaviour.CrossEndX(-1f, 6f));
        Assert.AreEqual(6f, EnemyBehaviour.CrossEndX(0f, 6f));
    }

    [Test]
    public void ScoutPosition_DefaultIsTheOldLevelCrossing()
    {
        Vector2 p = EnemyBehaviour.ScoutPosition(new Vector2(-3f, 1f), 0f, false, 6f, 0.5f);
        Assert.AreEqual(1.5f, p.x, 1e-4f);
        Assert.AreEqual(1f, p.y, 1e-4f);
    }

    [Test]
    public void ScoutPosition_DiagonalEndsAcrossAtItsNewHeight()
    {
        Vector2 p = EnemyBehaviour.ScoutPosition(new Vector2(3f, 2f), -3f, false, 6f, 1f);
        Assert.AreEqual(-6f, p.x, 1e-4f);
        Assert.AreEqual(-1f, p.y, 1e-4f);
    }

    [TestCase(-3f)]
    [TestCase(3f)]
    [TestCase(0f)]
    public void ScoutPosition_TunnelWeaveStaysInItsLane(float x)
    {
        Vector2 p = EnemyBehaviour.ScoutPosition(new Vector2(x, -2f), 4f, true, 6f, 1f);
        Assert.AreEqual(0.75f, Mathf.Abs(x - p.x), 1e-4f);
        Assert.LessOrEqual(Mathf.Abs(p.x), 3f);
        Assert.AreEqual(2f, p.y, 1e-4f);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ScoutReversesAndKeepsMovingAfterLosingTheLead(bool tunnel)
    {
        var start = new Vector2(-3, -1);
        Vector2 At(float seconds) => EnemyBehaviour.ScoutPosition(start, 2f, tunnel,
            EnemyBehaviour.DefaultCrossWidth, seconds * EnemyBehaviour.ScoutLegs / 3f);
        Assert.Greater(At(2).x, At(1).x);
        Assert.Less(At(3).x, At(2).x);
        Assert.Less(At(4).x, At(3).x);
        Assert.AreEqual(start, At(4));
        Assert.Greater(At(4.5f).x, At(4).x);
    }

    [Test]
    public void ChargeDirection_PointsAtLockedPlane()
    {
        Vector3 d = EnemyBehaviour.ChargeDirection(new Vector3(2, 1, 30), Vector2.zero, 16f);
        Vector3 expected = new Vector3(-2, -1, -16).normalized;
        Assert.That(d.z, Is.LessThan(0f));
        Assert.That(Vector3.Distance(d, expected), Is.LessThan(1e-4f));
    }

    [Test]
    public void SentryBurst_OnlyStartsWhenWholeBurstStaysDodgeable()
    {
        // Warn 0.7 s + 2 gaps of 0.18 s while the ship closes at 10 u/s: needs > 6 + 10.6 u.
        Assert.IsFalse(EnemyBehaviour.SentryCanStartBurst(9f, 10f, 0.7f, 3, 0.18f, 6f), "point-blank burst");
        Assert.IsTrue(EnemyBehaviour.SentryCanStartBurst(19f, 10f, 0.7f, 3, 0.18f, 6f));
        Assert.IsTrue(EnemyBehaviour.SentryCanStartBurst(7f, 0f, 0.7f, 3, 0.18f, 6f), "still ship");
        Assert.IsFalse(EnemyBehaviour.SentryCanStartBurst(-3f, 0f, 0.7f, 3, 0.18f, 6f), "already passed");
    }

    [Test]
    public void Behaviour_IdlesWithoutLivingTarget()
    {
        var go = new GameObject("Sentry");
        try
        {
            var enemy = go.AddComponent<EnemyBehaviour>();
            Assert.IsFalse(enemy.CanAttack(), "no target assigned");

            var ship = new GameObject("Ship");
            try
            {
                // PlayerHealth.Awake never ran (edit mode), so its shield is 0: a destroyed player.
                ship.AddComponent<PlayerHealth>();
                enemy.SetTarget(ship.transform);
                Assert.IsFalse(enemy.CanAttack(), "destroyed target");
            }
            finally { Object.DestroyImmediate(ship); }
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void Contact_DamagesOnceAndGivesFeedbackOnce()
    {
        var go = new GameObject("Charger");
        var fbGo = new GameObject("ContactFeedback");
        var ship = TestUtil.AliveShip();
        try
        {
            go.AddComponent<Rigidbody>();
            var enemy = TestUtil.Awake(go.AddComponent<EnemyBehaviour>());
            var fb = TestUtil.Awake(fbGo.AddComponent<ImpactFeedback>());
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(EnemyBehaviour).GetField("contactFeedback", flags).SetValue(enemy, fb);
            int damage = (int)typeof(EnemyBehaviour).GetField("contactDamage", flags).GetValue(enemy);
            var body = ship.AddComponent<Rigidbody>();
            body.isKinematic = true;
            var health = ship.GetComponent<PlayerHealth>();

            Assert.IsTrue(enemy.Contact(body));
            health.Protect(-1f); // protection from the first hit would hide a second one
            Assert.IsFalse(enemy.Contact(body), "a contact hurts only once");
            Assert.AreEqual(100 - damage, health.Shield);
            Assert.AreEqual(1, fb.Hits);
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(fbGo);
            Object.DestroyImmediate(ship);
        }
    }
}
