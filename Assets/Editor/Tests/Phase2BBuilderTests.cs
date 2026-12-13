using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class Phase2BBuilderTests
{
    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    [OneTimeSetUp]
    public void BuildOnce() => Phase2BBuilder.BuildAll(false);

    static GameObject Load(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab, path);
        return prefab;
    }

    static string Hash(string path)
    {
        using var sha = SHA1.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    [TestCase(Phase2BBuilder.ScoutPath, EnemyBehaviour.Mode.Scout, true)]
    [TestCase(Phase2BBuilder.ChargerPath, EnemyBehaviour.Mode.Charger, false)]
    [TestCase(Phase2BBuilder.SentryPath, EnemyBehaviour.Mode.Sentry, true)]
    public void Prefabs_HaveRequiredSetup(string path, EnemyBehaviour.Mode mode, bool shoots)
    {
        GameObject prefab = Load(path);
        var behaviour = prefab.GetComponent<EnemyBehaviour>();
        Assert.IsNotNull(behaviour);
        Assert.AreEqual(mode, behaviour.Kind);
        Assert.IsNotNull(prefab.GetComponent<EnemyHealth>());
        Assert.IsTrue(prefab.GetComponent<Rigidbody>().isKinematic);
        Assert.AreEqual(8, prefab.layer);

        Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
        Assert.AreEqual(1, colliders.Length, "one gameplay volume");
        Assert.AreSame(prefab, colliders[0].gameObject, "volume on the root");
        Assert.IsTrue(colliders[0].isTrigger);

        var telegraph = new SerializedObject(prefab.GetComponent<EnemyTelegraph>());
        Assert.Greater(telegraph.FindProperty("eyes").arraySize, 0);
        Assert.IsNotNull(telegraph.FindProperty("warnClip").objectReferenceValue);

        var data = new SerializedObject(behaviour);
        Assert.AreEqual(shoots, data.FindProperty("shotPrefab").objectReferenceValue != null);
        Assert.IsNotNull(new SerializedObject(prefab.GetComponent<EnemyHealth>())
            .FindProperty("destructionEffect").objectReferenceValue);
    }

    [TestCase(Phase2BBuilder.ScoutPath, ToneSynth.WarnPath)]
    [TestCase(Phase2BBuilder.SentryPath, ToneSynth.WarnPath)]
    [TestCase(Phase2BBuilder.ChargerPath, ToneSynth.ChargerWarnPath)]
    public void Prefabs_UseTheirWarningSound(string path, string clipPath)
    {
        var telegraph = new SerializedObject(Load(path).GetComponent<EnemyTelegraph>());
        Assert.AreEqual(clipPath, AssetDatabase.GetAssetPath(telegraph.FindProperty("warnClip").objectReferenceValue));
    }

    [Test]
    public void Sentry_FirstWaveBurstIsDodgeable()
    {
        // CombatWave spawns its first row 19 u ahead of a ship flying at 10 u/s.
        var data = new SerializedObject(Load(Phase2BBuilder.SentryPath).GetComponent<EnemyBehaviour>());
        float F(string n) => data.FindProperty(n).floatValue;
        float gapAtFirstCheck = 19f - 10f * F("firstDelay");
        Assert.IsTrue(EnemyBehaviour.SentryCanStartBurst(gapAtFirstCheck, 10f, F("sentryWarn"),
            data.FindProperty("burstCount").intValue, F("burstGap"), F("minFireDistance")),
            "a first-row Sentry must get a fair burst in");
    }

    [Test]
    public void Sentry_HitboxCoversRock()
    {
        GameObject prefab = Load(Phase2BBuilder.SentryPath);
        var box = prefab.GetComponent<BoxCollider>();
        Transform rock = prefab.transform.Find("Visual/Rock");
        Bounds local = rock.GetComponent<MeshFilter>().sharedMesh.bounds;
        Bounds hit = new Bounds(box.center, box.size + Vector3.one * 0.1f);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = local.center + Vector3.Scale(local.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 p = prefab.transform.InverseTransformPoint(rock.TransformPoint(corner));
            Assert.IsTrue(hit.Contains(p), $"rock corner {p} outside hitbox {hit}");
        }
    }

    [Test]
    public void Shot_PrefabSetup()
    {
        GameObject shot = Load(Phase2BBuilder.ShotPath);
        Assert.AreEqual(9, shot.layer);
        Assert.AreEqual(0, shot.GetComponentsInChildren<Collider>(true).Length);
        Assert.IsNotNull(shot.GetComponent<EnemyShot>());
    }

    [Test]
    public void Builder_IsIdempotent()
    {
        string[] paths = { Phase2BBuilder.ScoutPath, Phase2BBuilder.ChargerPath, Phase2BBuilder.SentryPath, Phase2BBuilder.ShotPath };
        int[] before = paths.Select(p => Load(p).GetComponentsInChildren<Transform>(true).Length).ToArray();
        Phase2BBuilder.BuildAll(false);
        int[] after = paths.Select(p => Load(p).GetComponentsInChildren<Transform>(true).Length).ToArray();
        CollectionAssert.AreEqual(before, after);
    }

    // Scenes (e.g. A's CombatWave in SampleScene) reference the prefab's EnemyHealth by local file id.
    [Test]
    public void Builder_KeepsComponentIds()
    {
        long Id(string path)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(Load(path).GetComponent<EnemyHealth>(), out _, out long id);
            return id;
        }
        long[] before = { Id(Phase2BBuilder.ScoutPath), Id(Phase2BBuilder.ChargerPath), Id(Phase2BBuilder.SentryPath) };
        Phase2BBuilder.BuildAll(false);
        long[] after = { Id(Phase2BBuilder.ScoutPath), Id(Phase2BBuilder.ChargerPath), Id(Phase2BBuilder.SentryPath) };
        CollectionAssert.AreEqual(before, after);
    }

    // Re-running the builder (and therefore these tests) must not dirty the committed prefabs.
    [Test]
    public void Builder_IsByteStable()
    {
        string[] paths = { Phase2BBuilder.ScoutPath, Phase2BBuilder.ChargerPath, Phase2BBuilder.SentryPath, Phase2BBuilder.ShotPath };
        string[] before = paths.Select(Hash).ToArray();
        Phase2BBuilder.BuildAll(false);
        CollectionAssert.AreEqual(before, paths.Select(Hash).ToArray());
    }

    [Test]
    public void SampleScene_Unchanged()
    {
        string before = Hash(SampleScenePath);
        Phase2BBuilder.BuildAll(false);
        Assert.AreEqual(before, Hash(SampleScenePath));
    }

    // LabB is copied once. Rebuilding must not overwrite it with whatever SampleScene holds today (the full game,
    // RunController included), which left a large scene diff after every test run.
    [Test]
    public void LabB_IsNotRecopiedFromTheGameScene()
    {
        Phase2BBuilder.BuildAll(false);
        string runController = AssetDatabase.AssetPathToGUID("Assets/Scripts/RunController.cs");
        Assert.IsNotEmpty(runController);
        StringAssert.DoesNotContain(runController, File.ReadAllText(Phase2BBuilder.LabBPath));
    }

    [TestCase(Phase2BBuilder.LabBPath)]
    public void Scene_WaveUsesTheThreeEnemies(string scenePath)
    {
        Assert.IsTrue(File.Exists(scenePath));
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            CombatWave wave = scene.GetRootGameObjects()
                .Select(r => r.GetComponentInChildren<CombatWave>(true)).First(w => w);
            SerializedProperty formation = new SerializedObject(wave).FindProperty("formation");
            var used = Enumerable.Range(0, formation.arraySize)
                .Select(i => AssetDatabase.GetAssetPath(formation.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue))
                .ToArray();
            CollectionAssert.AreEquivalent(new[] { Phase2BBuilder.ScoutPath, Phase2BBuilder.ChargerPath, Phase2BBuilder.SentryPath }, used);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void LabB_NotInBuild()
    {
        Assert.IsFalse(EditorBuildSettings.scenes.Any(s => s.path == Phase2BBuilder.LabBPath));
    }

    // ---------- F5: shared ImpactFeedback ----------

    static UnityEngine.Object Field(UnityEngine.Object target, string name) =>
        new SerializedObject(target).FindProperty(name).objectReferenceValue;

    [TestCase(Phase2BBuilder.ScoutPath)]
    [TestCase(Phase2BBuilder.ChargerPath)]
    [TestCase(Phase2BBuilder.SentryPath)]
    public void Enemies_HitSoundAndContactSpark(string path)
    {
        GameObject p = Load(path);
        var fb = p.GetComponent<ImpactFeedback>();
        Assert.IsNotNull(fb, "hit answer on the root");
        // Detached: the root source also carries the warning and the shots, and a pitch change on it bends those;
        // it is also destroyed with the enemy, which cut the killing blow's tick.
        Assert.IsNull(Field(fb, "voice"));
        Assert.AreEqual(ToneSynth.EnemyHitPath, AssetDatabase.GetAssetPath(Field(fb, "clip")));
        // A's PlayerWeapons leaves the spark to any enemy that owns an ImpactFeedback: it must be A's PulseHit.
        Assert.AreEqual("Assets/Prefabs/Combat/PulseHit.prefab", AssetDatabase.GetAssetPath(Field(fb, "effect")));

        var contact = (ImpactFeedback)Field(p.GetComponent<EnemyBehaviour>(), "contactFeedback");
        Assert.IsNotNull(contact);
        Assert.AreEqual("ContactFeedback", contact.name);
        Assert.AreSame(p.transform, contact.transform.parent);
        Assert.AreEqual(FeedbackAssets.HazardSparkPath, AssetDatabase.GetAssetPath(Field(contact, "effect")));
        Assert.AreEqual(LevelSounds.HazardHitPath, AssetDatabase.GetAssetPath(Field(contact, "clip")));
        Assert.IsNull(Field(contact, "voice"));

        // Deaths keep A's TargetBreak, which already plays its own break sound.
        Assert.AreEqual("Assets/Prefabs/Combat/TargetBreak.prefab",
            AssetDatabase.GetAssetPath(Field(p.GetComponent<EnemyHealth>(), "destructionEffect")));
    }

    [Test]
    public void TargetBreakIsUntouched()
    {
        const string targetBreak = "Assets/Prefabs/Combat/TargetBreak.prefab";
        string before = Hash(targetBreak);
        Phase2BBuilder.BuildAll(false);
        Assert.AreEqual(before, Hash(targetBreak));
    }
}
