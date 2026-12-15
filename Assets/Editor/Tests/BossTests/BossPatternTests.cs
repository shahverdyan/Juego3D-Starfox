using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class BossPatternTests
{
    [Test]
    public void FanLeavesEightShots() =>
        Assert.AreEqual(8, Enumerable.Range(0, BossPattern.Slots).Count(s => !BossPattern.InGap(s, 4)));

    [Test]
    public void SlotsSpanMinusFiveToFive()
    {
        Assert.AreEqual(-5f, BossPattern.SlotX(0));
        Assert.AreEqual(5f, BossPattern.SlotX(10));
    }

    [TestCase(-4f)]
    [TestCase(-1.2f)]
    [TestCase(0f)]
    [TestCase(3.9f)]
    public void FirstGapMovesThePlayerButStaysInside(float x)
    {
        int gap = BossPattern.FirstGapStart(x);
        Assert.That(gap, Is.InRange(BossPattern.MinGapStart, BossPattern.MaxGapStart));
        int playerSlot = Mathf.RoundToInt(x) + 5;
        Assert.AreNotEqual(playerSlot, gap + 1); // the gap's centre is never where the player already is
    }

    [Test]
    public void GapAlwaysMovesByStepAndBounces()
    {
        int direction = 1, gap = BossPattern.MaxGapStart - 1;
        for (int i = 0; i < 20; i++)
        {
            int next = BossPattern.NextGapStart(gap, ref direction);
            Assert.AreEqual(BossPattern.GapStep, Mathf.Abs(next - gap));
            Assert.That(next, Is.InRange(BossPattern.MinGapStart, BossPattern.MaxGapStart));
            gap = next;
        }
    }

    [Test]
    public void GapStaysInsideTheFlightBox()
    {
        // Ship limits are ±4 in X: the whole gap must be reachable.
        for (int g = BossPattern.MinGapStart; g <= BossPattern.MaxGapStart; g++)
        {
            Assert.GreaterOrEqual(BossPattern.SlotX(g + 1), -4f);
            Assert.LessOrEqual(BossPattern.SlotX(g + 1), 4f);
        }
    }

    [Test]
    public void DeathBlastsVisitEveryLightOnceFasterAndFaster()
    {
        CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, Enumerable.Range(0, 8).Select(i => BossPattern.BlastLight(i, 8)));
        Assert.AreEqual(0, BossPattern.BlastLight(3, 0));
        Assert.AreEqual(0f, BossPattern.BlastTime(0, 8));
        float gap = float.PositiveInfinity;
        for (int i = 1; i < 8; i++)
        {
            float next = BossPattern.BlastTime(i, 8) - BossPattern.BlastTime(i - 1, 8);
            Assert.Less(next, gap);
            gap = next;
        }
        Assert.Less(BossPattern.BlastTime(7, 8), BossPattern.Collapse, "a still moment before the final blast");
    }

    [Test]
    public void FuryIsHarder()
    {
        Assert.AreEqual(1.1f * 0.75f, BossPattern.WarnTime(1.1f, true), 1e-5f);
        Assert.AreEqual(1.1f, BossPattern.WarnTime(1.1f, false));
        Assert.AreEqual(2, BossPattern.FanVolleys(false));
        Assert.AreEqual(3, BossPattern.FanVolleys(true));
        Assert.AreEqual(5, BossPattern.BurstShots(false));
        Assert.AreEqual(7, BossPattern.BurstShots(true));
    }
}
