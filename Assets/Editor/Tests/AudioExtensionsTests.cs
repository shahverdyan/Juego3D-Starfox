using NUnit.Framework;
using UnityEngine;

public class AudioExtensionsTests
{
    GameObject go;

    [TearDown]
    public void TearDown() { if (go) Object.DestroyImmediate(go); }

    AudioSource Source()
    {
        go = new GameObject("Voice");
        return go.AddComponent<AudioSource>();
    }

    [Test]
    public void PlayVaried_SetsPitchInsideTheRange()
    {
        AudioSource voice = Source();
        AudioClip clip = AudioClip.Create("c", 441, 1, 44100, false);
        for (int i = 0; i < 20; i++)
        {
            Assert.IsTrue(voice.PlayVaried(clip, 0.9f, 1.1f));
            Assert.That(voice.pitch, Is.InRange(0.9f, 1.1f));
        }
        Object.DestroyImmediate(clip);
    }

    [Test]
    public void PlayVaried_IgnoresMissingSourceOrClip()
    {
        AudioSource voice = Source();
        voice.pitch = 1f;
        Assert.IsFalse(voice.PlayVaried(null, 0.5f, 0.6f));
        Assert.AreEqual(1f, voice.pitch);
        AudioSource none = null;
        AudioClip clip = AudioClip.Create("c", 441, 1, 44100, false);
        Assert.IsFalse(none.PlayVaried(clip, 0.9f, 1.1f));
        Object.DestroyImmediate(clip);
    }
}
