using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using static TestUtil;

public class MusicPlayerTests
{
    GameObject go;
    AudioSource level, boss;
    MusicPlayer music;

    [SetUp]
    public void Create()
    {
        go = new GameObject("Music");
        level = go.AddComponent<AudioSource>();
        boss = go.AddComponent<AudioSource>();
        music = go.AddComponent<MusicPlayer>();
        SetPrivate(music, "level", level);
        SetPrivate(music, "boss", boss);
        SetPrivate(music, "levelTail", go.AddComponent<AudioSource>());
        SetPrivate(music, "levelVolume", 0.4f);
        SetPrivate(music, "bossVolume", 0.3f);
        SetPrivate(music, "fadeTime", 1f);
    }

    [TearDown]
    public void Remove() => Object.DestroyImmediate(go);

    [Test]
    public void TheFightCrossfadesToTheBossThemeAndBack()
    {
        music.Step(0.5f, true);
        Assert.Greater(level.volume, 0f);
        Assert.Greater(boss.volume, 0f);
        music.Step(0.6f, true);
        Assert.AreEqual(0f, level.volume, 1e-4f);
        Assert.AreEqual(0.3f, boss.volume, 1e-4f);

        music.Step(0.5f, false);
        Assert.Greater(level.volume, 0f);
        Assert.Greater(boss.volume, 0f);
        music.Step(0.6f, false);
        Assert.AreEqual(0.4f, level.volume, 1e-4f);
        Assert.AreEqual(0f, boss.volume, 1e-4f);
    }

    [Test]
    public void LeavingTheFightDuringTheFadeNeverJumpsInVolume()
    {
        music.Step(0.5f, true);
        float before = boss.volume;
        music.Step(0.01f, false);
        Assert.Less(boss.volume, before);
        Assert.AreEqual(before, boss.volume, 0.02f);
    }

    [Test]
    public void TheGameSceneHasBothThemesLooping()
    {
        var scene = EditorSceneManager.OpenPreviewScene(BuilderKit.SampleScenePath);
        try
        {
            var player = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MusicPlayer>(true)).Single();
            Assert.IsTrue(player.isActiveAndEnabled);
            Assert.IsInstanceOf<RunController>(Ref(player, "run"));
            var first = (AudioSource)Ref(player, "level");
            var second = (AudioSource)Ref(player, "boss");
            Assert.AreEqual("Assets/Audio/Music/LevelTheme.ogg", AssetDatabase.GetAssetPath(first.clip));
            Assert.AreEqual("Assets/Audio/Music/BossTheme.WAV", AssetDatabase.GetAssetPath(second.clip));
            Assert.IsTrue(first.loop && first.playOnAwake, "level theme");
            Assert.IsTrue(second.loop && !second.playOnAwake, "boss theme");
            var tail = (AudioSource)Ref(player, "levelTail");
            Assert.AreSame(first.clip, tail.clip);
            Assert.IsFalse(tail.playOnAwake, "second voice of the level theme");
            Assert.AreEqual(3, new[] { first, second, tail }.Distinct().Count());
            Assert.AreEqual(0f, first.spatialBlend + second.spatialBlend + tail.spatialBlend);
            // It must start again before the end of the file.
            var settings = new SerializedObject(player);
            Assert.Less(settings.FindProperty("levelEnd").floatValue + settings.FindProperty("loopFade").floatValue, first.clip.length);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
