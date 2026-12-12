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

    [Test]
    public void LabB_HasEnemyFormation()
    {
        Assert.IsTrue(File.Exists(Phase2BBuilder.LabBPath));
        var scene = EditorSceneManager.OpenScene(Phase2BBuilder.LabBPath, OpenSceneMode.Additive);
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
}
