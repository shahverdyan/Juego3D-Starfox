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
    public void HazardSparkIsSmallSelfCleaningBurst()
    {
        ParticleSystem ps = FeedbackAssets.HazardSpark();
        Assert.IsNotNull(ps);
        Assert.IsFalse(ps.main.loop);
        Assert.IsTrue(ps.main.playOnAwake);
        Assert.AreEqual(ParticleSystemStopAction.Destroy, ps.main.stopAction);
        Assert.LessOrEqual(ps.main.startSize.constantMax, 0.6f, "the pulse never covers the reticle");
        Transform sparks = ps.transform.Find("Sparks");
        Assert.IsNotNull(sparks);
        var child = sparks.GetComponent<ParticleSystem>();
        Assert.IsNotNull(child);
        Assert.IsFalse(child.main.loop);
        Assert.That(child.emission.GetBurst(0).count.constantMax, Is.InRange(12f, 18f));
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
