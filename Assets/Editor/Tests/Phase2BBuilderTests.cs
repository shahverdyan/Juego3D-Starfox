using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TestUtil;

public class Phase2BBuilderTests
{
    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    [OneTimeSetUp]
    public void BuildOnce() => Phase2BBuilder.BuildAll(false);

    [TestCase(Phase2BBuilder.ScoutPath, EnemyBehaviour.Mode.Scout, true)]
    [TestCase(Phase2BBuilder.ChargerPath, EnemyBehaviour.Mode.Charger, false)]
    [TestCase(Phase2BBuilder.SentryPath, EnemyBehaviour.Mode.Sentry, true)]
    public void Prefabs_HaveRequiredSetup(string path, EnemyBehaviour.Mode mode, bool shoots)
    {
        GameObject prefab = LoadPrefab(path);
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
        var telegraph = new SerializedObject(LoadPrefab(path).GetComponent<EnemyTelegraph>());
        Assert.AreEqual(clipPath, AssetDatabase.GetAssetPath(telegraph.FindProperty("warnClip").objectReferenceValue));
    }

    [Test]
    public void Sentry_FirstWaveBurstIsDodgeable()
    {
        // CombatWave spawns its first row 19 u ahead of a ship flying at 10 u/s.
        var data = new SerializedObject(LoadPrefab(Phase2BBuilder.SentryPath).GetComponent<EnemyBehaviour>());
        float F(string n) => data.FindProperty(n).floatValue;
        float gapAtFirstCheck = 19f - 10f * F("firstDelay");
        Assert.IsTrue(EnemyBehaviour.SentryCanStartBurst(gapAtFirstCheck, 10f, F("sentryWarn"),
            data.FindProperty("burstCount").intValue, F("burstGap"), F("minFireDistance")),
            "a first-row Sentry must get a fair burst in");
    }

    [Test]
    public void Sentry_HitboxCoversBase()
    {
        GameObject prefab = LoadPrefab(Phase2BBuilder.SentryPath);
        var box = prefab.GetComponent<BoxCollider>();
        Transform rock = prefab.transform.Find("Visual/Base");
        Bounds local = rock.GetComponent<MeshFilter>().sharedMesh.bounds;
        Bounds hit = new Bounds(box.center, box.size + Vector3.one * 0.1f);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = local.center + Vector3.Scale(local.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 p = prefab.transform.InverseTransformPoint(rock.TransformPoint(corner));
            Assert.IsTrue(hit.Contains(p), $"base corner {p} outside hitbox {hit}");
        }
    }

    [Test]
    public void Shot_PrefabSetup()
    {
        GameObject shot = LoadPrefab(Phase2BBuilder.ShotPath);
        Assert.AreEqual(9, shot.layer);
        Assert.AreEqual(0, shot.GetComponentsInChildren<Collider>(true).Length);
        Assert.IsNotNull(shot.GetComponent<EnemyShot>());
    }

    // The scenery is blue, cyan, amber and white. A shot or the boss core must stay red or orange on screen: too much
    // green and blue in a bright emission tonemaps to the pale yellow of a lamp.
    [TestCase("EnemyShotGlow", 0.1f)]
    [TestCase("BossCore", 0.15f)]
    public void ThreatGlow_StaysSaturated(string material, float maxGreen)
    {
        string path = AssetDatabase.FindAssets($"{material} t:Material").Select(AssetDatabase.GUIDToAssetPath)
            .Single(p => Path.GetFileNameWithoutExtension(p) == material);
        Color glow = AssetDatabase.LoadAssetAtPath<Material>(path).GetColor("_EmissionColor");
        Assert.GreaterOrEqual(glow.r, 2f);
        Assert.Less(glow.g / glow.r, maxGreen);
        Assert.Less(glow.b / glow.r, 0.1f);
    }

    // Dark hulls get lost against a dark tunnel: each flying enemy shows lit edges to the pilot.
    [TestCase(Phase2BBuilder.ScoutPath)]
    [TestCase(Phase2BBuilder.ChargerPath)]
    public void FlyingEnemies_ShowLitEdgesFromTheFront(string path)
    {
        GameObject prefab = LoadPrefab(path);
        float lit = 0f;
        foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh.colors.Length == 0) continue; // the eye is a plain sphere
            Vector3[] at = mesh.vertices.Select(v => prefab.transform.InverseTransformPoint(filter.transform.TransformPoint(v))).ToArray();
            int[] t = mesh.triangles;
            float flip = filter.transform.lossyScale.x < 0f ? -1f : 1f;
            for (int i = 0; i < t.Length; i += 3)
            {
                if (mesh.uv[t[i]].y < 0.5f) continue;
                float facing = -0.5f * flip * Vector3.Cross(at[t[i + 1]] - at[t[i]], at[t[i + 2]] - at[t[i]]).z;
                if (facing > 0f) lit += facing;
            }
        }
        Assert.Greater(lit, 0.12f, "lit area seen from the front");
    }

    [Test]
    public void Builder_IsIdempotent()
    {
        string[] paths = { Phase2BBuilder.ScoutPath, Phase2BBuilder.ChargerPath, Phase2BBuilder.SentryPath, Phase2BBuilder.ShotPath };
        int[] before = paths.Select(p => LoadPrefab(p).GetComponentsInChildren<Transform>(true).Length).ToArray();
        Phase2BBuilder.BuildAll(false);
        int[] after = paths.Select(p => LoadPrefab(p).GetComponentsInChildren<Transform>(true).Length).ToArray();
        CollectionAssert.AreEqual(before, after);
    }

    // Scenes (e.g. A's CombatWave in SampleScene) reference the prefab's EnemyHealth by local file id.
    [Test]
    public void Builder_KeepsComponentIds()
    {
        long Id(string path)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(LoadPrefab(path).GetComponent<EnemyHealth>(), out _, out long id);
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

    // ---------- F6: orbital meshes ----------

    [TestCase(Phase2BBuilder.ScoutPath, "Manta", "ScoutTrim")]
    [TestCase(Phase2BBuilder.ChargerPath, "ChargerHull", "ChargerPincer")]
    [TestCase(Phase2BBuilder.SentryPath, "SentryBase", "SentryHead")]
    public void Enemies_UseOrbitalMeshes(string path, params string[] expected)
    {
        var filters = LoadPrefab(path).GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != "Eye").ToArray();
        Assert.IsTrue(filters.All(f => f.sharedMesh), "missing mesh");
        CollectionAssert.AreEquivalent(expected, filters
            .Select(f => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(f.sharedMesh))).Distinct());
    }

    [TestCase(Phase2BBuilder.ScoutPath)]
    [TestCase(Phase2BBuilder.ChargerPath)]
    [TestCase(Phase2BBuilder.SentryPath)]
    public void FlashRenderers_CoverTheHullAndSupportEmission(string path)
    {
        GameObject prefab = LoadPrefab(path);
        SerializedProperty flash = new SerializedObject(prefab.GetComponent<EnemyHitReaction>()).FindProperty("flashRenderers");
        var parts = Enumerable.Range(0, flash.arraySize).Select(i => (Renderer)flash.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        CollectionAssert.AreEquivalent(prefab.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name != "Eye"), parts);
        foreach (Renderer part in parts) Assert.IsTrue(part.sharedMaterial.HasProperty("_EmissionColor"), part.name);
    }

    // A new look must never change the fight.
    [TestCase(Phase2BBuilder.ScoutPath, 50, 15)]
    [TestCase(Phase2BBuilder.ChargerPath, 100, 25)]
    [TestCase(Phase2BBuilder.SentryPath, 125, 20)]
    public void Enemies_KeepTheirNumbers(string path, int health, int contact)
    {
        GameObject prefab = LoadPrefab(path);
        Assert.AreEqual(health, new SerializedObject(prefab.GetComponent<EnemyHealth>()).FindProperty("maxHealth").intValue);
        Assert.AreEqual(contact, new SerializedObject(prefab.GetComponent<EnemyBehaviour>()).FindProperty("contactDamage").intValue);
        if (path == Phase2BBuilder.ScoutPath)
            Assert.AreEqual(new Vector3(1.4f, 0.4f, 1.3f), prefab.GetComponent<BoxCollider>().size);
        else if (path == Phase2BBuilder.SentryPath)
            Assert.AreEqual(new Vector3(1.2f, 2.5f, 1.7f), prefab.GetComponent<BoxCollider>().size);
        else
        {
            var capsule = prefab.GetComponent<CapsuleCollider>();
            Assert.AreEqual(0.45f, capsule.radius);
            Assert.AreEqual(2.4f, capsule.height);
        }
    }

    // The barrels must end at the muzzles: this fails if the mesh is imported back to front.
    [Test]
    public void SentryBarrels_FaceTheShip()
    {
        Transform head = LoadPrefab(Phase2BBuilder.SentryPath).transform.Find("Visual/Head");
        Transform model = head.Find("HeadModel");
        Bounds mesh = model.GetComponent<MeshFilter>().sharedMesh.bounds;
        float a = head.InverseTransformPoint(model.TransformPoint(mesh.min)).z;
        float b = head.InverseTransformPoint(model.TransformPoint(mesh.max)).z;
        Assert.AreEqual(head.Find("MuzzleL").localPosition.z, Mathf.Min(a, b), 0.02f);
    }

    // ---------- F5: shared ImpactFeedback ----------

    [TestCase(Phase2BBuilder.ScoutPath)]
    [TestCase(Phase2BBuilder.ChargerPath)]
    [TestCase(Phase2BBuilder.SentryPath)]
    public void Enemies_HitSoundAndContactSpark(string path)
    {
        GameObject p = LoadPrefab(path);
        var fb = p.GetComponent<ImpactFeedback>();
        Assert.IsNotNull(fb, "hit answer on the root");
        // Detached: the root source also carries the warning and the shots, and a pitch change on it bends those;
        // it is also destroyed with the enemy, which cut the killing blow's tick.
        Assert.IsNull(Ref(fb, "voice"));
        Assert.AreEqual(ToneSynth.EnemyHitPath, AssetDatabase.GetAssetPath(Ref(fb, "clip")));
        // A's PlayerWeapons leaves the spark to any enemy that owns an ImpactFeedback: it must be A's PulseHit.
        Assert.AreEqual("Assets/Prefabs/Combat/PulseHit.prefab", AssetDatabase.GetAssetPath(Ref(fb, "effect")));

        var contact = (ImpactFeedback)Ref(p.GetComponent<EnemyBehaviour>(), "contactFeedback");
        Assert.IsNotNull(contact);
        Assert.AreEqual("ContactFeedback", contact.name);
        Assert.AreSame(p.transform, contact.transform.parent);
        Assert.AreEqual(FeedbackAssets.HazardSparkPath, AssetDatabase.GetAssetPath(Ref(contact, "effect")));
        Assert.AreEqual(LevelSounds.HazardHitPath, AssetDatabase.GetAssetPath(Ref(contact, "clip")));
        Assert.IsNull(Ref(contact, "voice"));

        // Deaths keep A's TargetBreak, which already plays its own break sound.
        Assert.AreEqual("Assets/Prefabs/Combat/TargetBreak.prefab",
            AssetDatabase.GetAssetPath(Ref(p.GetComponent<EnemyHealth>(), "destructionEffect")));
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
