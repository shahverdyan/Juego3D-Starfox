using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class BuilderKitTests
{
    GameObject go;

    [SetUp]
    public void SetUp() => go = new GameObject("Kit");

    [TearDown]
    public void TearDown() { if (go) Object.DestroyImmediate(go); }

    [Test]
    public void KinematicBody_IsKinematicWithoutGravity()
    {
        Rigidbody body = BuilderKit.KinematicBody(go);
        Assert.AreSame(go.GetComponent<Rigidbody>(), body);
        Assert.IsTrue(body.isKinematic);
        Assert.IsFalse(body.useGravity);
    }

    [Test]
    public void Voice_IsQuietUntilPlayedWithGivenBlendAndVolume()
    {
        AudioSource voice = BuilderKit.Voice(go, 0.6f, 0.8f);
        Assert.AreSame(go.GetComponent<AudioSource>(), voice);
        Assert.IsFalse(voice.playOnAwake);
        Assert.AreEqual(0.6f, voice.spatialBlend);
        Assert.AreEqual(0.8f, voice.volume);
    }

    [TestCase(BuilderKit.SampleScenePath)]
    [TestCase(BuilderKit.TargetBreakPath)]
    [TestCase(BuilderKit.PulseHitPath)]
    [TestCase(BuilderKit.SparkMaterialPath)]
    public void SharedPaths_Exist(string path) => Assert.IsNotNull(AssetDatabase.LoadMainAssetAtPath(path), path);
}
