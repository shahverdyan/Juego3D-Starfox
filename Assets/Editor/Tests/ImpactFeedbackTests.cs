using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static TestUtil;

public class ImpactFeedbackTests
{
    readonly List<GameObject> spawned = new List<GameObject>();
    HashSet<ParticleSystem> before;

    static ParticleSystem[] AllParticles() =>
        Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    [SetUp]
    public void SetUp() => before = new HashSet<ParticleSystem>(AllParticles());

    [TearDown]
    public void TearDown()
    {
        // Spawned effects are unparented copies: clear the particle systems this test created, and only those.
        foreach (var ps in AllParticles())
            if (ps && !before.Contains(ps)) Object.DestroyImmediate(ps.gameObject);
        foreach (var go in spawned) if (go) Object.DestroyImmediate(go);
        foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (src.gameObject.name == "One shot audio" || src.gameObject.name == "ImpactSound")
                Object.DestroyImmediate(src.gameObject);
        spawned.Clear();
    }

    GameObject New(string name)
    {
        var go = new GameObject(name);
        spawned.Add(go);
        return go;
    }

    ImpactFeedback Feedback(GameObject go)
    {
        var fb = go.AddComponent<ImpactFeedback>();
        TestUtil.Awake(fb);
        return fb;
    }

    [Test]
    public void Play_CountsAndSpawnsEffect()
    {
        var effect = New("Effect").AddComponent<ParticleSystem>();
        var fb = Feedback(New("Part"));
        SetPrivate(fb, "effect", effect);

        Assert.IsTrue(fb.Play(Vector3.one, 10f));
        Assert.AreEqual(1, fb.Hits);
        var systems = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        Assert.AreEqual(2, systems.Length, "the original effect plus one spawned copy");
    }

    [Test]
    public void Play_GroupsCallsWithinMinInterval()
    {
        var fb = Feedback(New("Part"));
        Assert.IsTrue(fb.Play(Vector3.zero, 10f));
        Assert.IsFalse(fb.Play(Vector3.zero, 10.03f));
        Assert.IsTrue(fb.Play(Vector3.zero, 10.06f));
        Assert.AreEqual(2, fb.Hits);
    }

    [Test]
    public void SubscribesToEnemyHealthHit()
    {
        var go = New("Enemy");
        var health = TestUtil.Awake(go.AddComponent<EnemyHealth>());
        var fb = Feedback(go);
        Assert.IsTrue(health.TakeDamage(5, Vector3.zero));
        Assert.AreEqual(1, fb.Hits);
    }

    [Test]
    public void WorksWithoutEnemyHealthOrVoice()
    {
        var fb = Feedback(New("Rock"));
        SetPrivate(fb, "clip", AudioClip.Create("Tick", 441, 1, 44100, false));
        // PlayClipAtPoint schedules Destroy, which Unity only reports as an error outside Play mode.
        LogAssert.ignoreFailingMessages = true;
        Assert.DoesNotThrow(() => fb.Play(Vector3.zero, 1f));
        Assert.AreEqual(1, fb.Hits);
    }

    [Test]
    public void Play_WithoutVoiceUsesMostly2DSoundAtThePoint()
    {
        // A fully 3D clip at the contact point loses ~80 % of its gain at the camera, 4.45 u behind the ship.
        var fb = Feedback(New("Rock"));
        var clip = AudioClip.Create("Thud", 441, 1, 44100, false);
        SetPrivate(fb, "clip", clip);
        LogAssert.ignoreFailingMessages = true; // timed Destroy is reported as an error outside Play mode
        fb.Play(new Vector3(1f, 2f, 3f), 1f);

        AudioSource source = null;
        foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (src.gameObject.name == "ImpactSound") source = src;
        Assert.IsNotNull(source, "a temporary source plays the clip");
        Assert.AreEqual(new Vector3(1f, 2f, 3f), source.transform.position);
        Assert.AreEqual(0.3f, source.spatialBlend, 1e-4f);
        Assert.AreSame(clip, source.clip);
    }

    [Test]
    public void PlayAt_IsMostly2DWithGivenVolumeAndPitch()
    {
        var clip = AudioClip.Create("Chord", 441, 1, 44100, false);
        LogAssert.ignoreFailingMessages = true; // timed Destroy is reported as an error outside Play mode
        ImpactFeedback.PlayAt(clip, new Vector3(0f, 1f, 2f), 0.4f, pitch: 1.2f);

        AudioSource source = null;
        foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (src.gameObject.name == "ImpactSound") source = src;
        Assert.IsNotNull(source);
        Assert.AreSame(clip, source.clip);
        Assert.AreEqual(0.3f, source.spatialBlend, 1e-4f);
        Assert.AreEqual(0.4f, source.volume, 1e-4f);
        Assert.AreEqual(1.2f, source.pitch, 1e-4f);
    }
}
