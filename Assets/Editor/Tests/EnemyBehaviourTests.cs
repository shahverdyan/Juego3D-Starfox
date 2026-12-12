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
}
