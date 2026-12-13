using System;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;

public class FeedbackAssetsTests
{
    static string Hash(string path)
    {
        using var sha = SHA1.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    [Test]
    public void HazardSparkIsOnlySmallSparks()
    {
        // IonSpark.mat is an untextured opaque quad: any particle bigger than a spark reads as a solid square.
        // A's ContactPulse ring already marks the contact, so there is no flash of our own.
        ParticleSystem ps = FeedbackAssets.HazardSpark();
        Assert.IsNotNull(ps);
        Assert.IsFalse(ps.main.loop);
        Assert.IsTrue(ps.main.playOnAwake);
        Assert.AreEqual(ParticleSystemStopAction.Destroy, ps.main.stopAction);
        Assert.LessOrEqual(ps.main.startSize.constantMax, 0.1f);
        Assert.IsFalse(ps.sizeOverLifetime.enabled, "sparks never grow");
        Assert.AreEqual(1, ps.GetComponentsInChildren<ParticleSystem>(true).Length, "no separate flash");
        Assert.That(ps.emission.GetBurst(0).count.constantMax, Is.InRange(12f, 18f));
    }

    [Test]
    public void HazardSparkRebuildsIdentically()
    {
        FeedbackAssets.HazardSpark();
        string before = Hash(FeedbackAssets.HazardSparkPath);
        FeedbackAssets.HazardSpark();
        Assert.AreEqual(before, Hash(FeedbackAssets.HazardSparkPath));
    }
}
