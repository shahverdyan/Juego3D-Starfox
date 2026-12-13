using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class ImpactFeedbackTests
{
    readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        // Spawned effects are unparented copies: clear every particle system the test left behind.
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(ps.gameObject);
        foreach (var go in spawned) if (go) Object.DestroyImmediate(go);
        foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (src.gameObject.name == "One shot audio") Object.DestroyImmediate(src.gameObject);
        spawned.Clear();
    }

    GameObject New(string name)
    {
        var go = new GameObject(name);
        spawned.Add(go);
        return go;
    }

    static void SetField(Object target, string name, object value) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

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
        SetField(fb, "effect", effect);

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
        SetField(fb, "clip", AudioClip.Create("Tick", 441, 1, 44100, false));
        // PlayClipAtPoint schedules Destroy, which Unity only reports as an error outside Play mode.
        LogAssert.ignoreFailingMessages = true;
        Assert.DoesNotThrow(() => fb.Play(Vector3.zero, 1f));
        Assert.AreEqual(1, fb.Hits);
    }
}
