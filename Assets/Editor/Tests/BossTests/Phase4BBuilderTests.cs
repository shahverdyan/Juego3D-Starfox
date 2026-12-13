using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class Phase4BBuilderTests
{
    const int EnemyLayer = Layers.Enemy;

    [OneTimeSetUp]
    public void BuildOnce() => Phase4BBuilder.BuildAll(false);

    static GameObject Warden()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Phase4BBuilder.WardenPath);
        Assert.IsNotNull(prefab, Phase4BBuilder.WardenPath);
        return prefab;
    }

    static Object Field(Object target, string name) => new SerializedObject(target).FindProperty(name).objectReferenceValue;

    [Test]
    public void WardenIsWired()
    {
        var boss = Warden().GetComponent<BossController>();
        Assert.IsNotNull(boss);
        var so = new SerializedObject(boss);
        var core = (EnemyHealth)so.FindProperty("core").objectReferenceValue;
        Assert.IsNotNull(core);
        Assert.AreEqual(1100, new SerializedObject(core).FindProperty("maxHealth").intValue);
        var coreCollider = (Collider)so.FindProperty("coreCollider").objectReferenceValue;
        Assert.IsFalse(coreCollider.enabled);
        Assert.IsTrue(coreCollider.isTrigger);
        Assert.AreEqual(2, so.FindProperty("plates").arraySize);
        // Shots leave from the 8 crown lights that pulse in the warning.
        SerializedProperty muzzles = so.FindProperty("muzzles");
        Assert.AreEqual(8, muzzles.arraySize);
        for (int i = 0; i < muzzles.arraySize; i++)
            StringAssert.StartsWith("Tip", ((Transform)muzzles.GetArrayElementAtIndex(i).objectReferenceValue).name);
        Assert.AreEqual(Phase4BBuilder.MuzzleFlashPath,
            AssetDatabase.GetAssetPath(so.FindProperty("muzzleFlash").objectReferenceValue));
        Assert.IsNotNull(so.FindProperty("crown").objectReferenceValue);
        Assert.IsNotNull(so.FindProperty("visual").objectReferenceValue);
        Assert.IsNotNull(so.FindProperty("shotPrefab").objectReferenceValue);
        Assert.IsNotNull(so.FindProperty("explosionEffect").objectReferenceValue);
        Assert.AreEqual(26f, so.FindProperty("holdZ").floatValue);
        Assert.AreEqual(0.9f, so.FindProperty("warnTime").floatValue, 1e-4f);
        Assert.AreEqual(0.3f, so.FindProperty("plateTime").floatValue, 1e-4f);
        Assert.AreEqual(2.5f, so.FindProperty("exposedTime").floatValue, 1e-4f);
        Assert.AreEqual(0.4f, so.FindProperty("restTime").floatValue, 1e-4f);
        Assert.AreEqual(0.5f, so.FindProperty("pressureGap").floatValue, 1e-4f);
        Assert.AreEqual(9, so.FindProperty("furyRenderers").arraySize); // 8 crown stripes + rim
        foreach (string clip in new[] { "enterClip", "openClip", "shotClip", "explodeClip", "furyClip" })
            Assert.IsNotNull(so.FindProperty(clip).objectReferenceValue, clip);

        var telegraph = boss.GetComponent<EnemyTelegraph>();
        Assert.AreSame(telegraph, so.FindProperty("telegraph").objectReferenceValue);
        Assert.AreEqual(8, new SerializedObject(telegraph).FindProperty("eyes").arraySize);
        Assert.IsTrue(boss.GetComponent<Rigidbody>().isKinematic);
    }

    [Test]
    public void PlatesAreArmour()
    {
        var plates = Warden().GetComponentsInChildren<ArmorPlate>(true);
        Assert.AreEqual(2, plates.Length);
        foreach (ArmorPlate plate in plates)
        {
            Assert.AreEqual(100000, new SerializedObject(plate.GetComponent<EnemyHealth>()).FindProperty("maxHealth").intValue);
            Assert.AreEqual(EnemyLayer, plate.gameObject.layer);
            Assert.IsTrue(plate.GetComponent<BoxCollider>().isTrigger);
            Assert.IsNotNull(Field(plate, "blockEffect"));
            Assert.IsNotNull(Field(plate, "blockClip"));
            Assert.IsNotNull(Field(plate, "visual"));
            Assert.AreSame(plate.GetComponent<AudioSource>(), Field(plate, "voice"), "own source: no shared pitch");
        }
    }

    [Test]
    public void CoreHitsHaveTheirOwnSparkAndSound()
    {
        var core = (EnemyHealth)Field(Warden().GetComponent<BossController>(), "core");
        var feedback = core.GetComponent<ImpactFeedback>();
        Assert.IsNotNull(feedback);
        Assert.AreSame(core.GetComponent<AudioSource>(), Field(feedback, "voice"));
        Assert.AreEqual(BossSounds.CoreHitPath, AssetDatabase.GetAssetPath(Field(feedback, "clip")));
        Assert.AreEqual(Phase4BBuilder.CoreSparkPath, AssetDatabase.GetAssetPath(Field(feedback, "effect")));
    }

    [Test]
    public void CollidersOnlyOnPlayableVolumes()
    {
        var owners = Warden().GetComponentsInChildren<Collider>(true).Select(c => c.gameObject.name).OrderBy(n => n);
        CollectionAssert.AreEqual(new[] { "Core", "PlateL", "PlateR" }, owners.ToArray());
        foreach (Collider c in Warden().GetComponentsInChildren<Collider>(true))
            Assert.AreEqual(EnemyLayer, c.gameObject.layer, c.name);
    }

    [Test]
    public void VisualHoldsOnlyMeshes()
    {
        var visual = (Transform)Field(Warden().GetComponent<BossController>(), "visual");
        Assert.IsEmpty(visual.GetComponentsInChildren<Collider>(true));
        Assert.IsEmpty(visual.GetComponentsInChildren<MonoBehaviour>(true));
    }

    [Test]
    public void CoreFlashReturnsToItsGlow()
    {
        var core = (EnemyHealth)Field(Warden().GetComponent<BossController>(), "core");
        var reaction = core.GetComponent<EnemyHitReaction>();
        var rest = new SerializedObject(reaction).FindProperty("restColor").colorValue;
        Assert.Greater(rest.maxColorComponent, 1f, "the core glows between hits");
    }

    [Test]
    public void BuildIsDeterministic()
    {
        string[] files = { Phase4BBuilder.WardenPath, Phase4BBuilder.PlateSparkPath, BossSounds.EnterPath, BossSounds.ExplodePath };
        string Hash() => string.Join(",", files.Select(f => Convert.ToBase64String(MD5.Create().ComputeHash(File.ReadAllBytes(f)))));
        string before = Hash();
        Phase4BBuilder.BuildAll(false);
        Assert.AreEqual(before, Hash());
    }

    [Test]
    public void LabBossIsOutsideTheBuild()
    {
        Assert.IsTrue(File.Exists(Phase4BBuilder.LabBossPath));
        CollectionAssert.DoesNotContain(EditorBuildSettings.scenes.Select(s => s.path).ToArray(), Phase4BBuilder.LabBossPath);
    }
}

public class EnemyHitReactionRestTests
{
    [Test]
    public void FlashEndsOnTheRestColour()
    {
        var go = new GameObject("Glowing");
        try
        {
            TestUtil.Awake(go.AddComponent<EnemyHealth>());
            var renderer = go.AddComponent<MeshRenderer>();
            var reaction = go.AddComponent<EnemyHitReaction>();
            Color rest = new Color(3f, 1.2f, 0.2f);
            var so = new SerializedObject(reaction);
            so.FindProperty("restColor").colorValue = rest;
            so.FindProperty("flashRenderers").arraySize = 1;
            so.FindProperty("flashRenderers").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            so.ApplyModifiedPropertiesWithoutUndo();
            TestUtil.Awake(reaction);

            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(EnemyHitReaction).GetMethod("OnHit", Private).Invoke(reaction, new object[] { Vector3.zero });
            typeof(EnemyHitReaction).GetField("flashUntil", Private).SetValue(reaction, -1f);
            typeof(EnemyHitReaction).GetMethod("Update", Private).Invoke(reaction, null);

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Color shown = block.GetColor("_EmissionColor");
            Assert.AreEqual(rest.r, shown.r, 1e-3f);
            Assert.AreEqual(rest.g, shown.g, 1e-3f);
            Assert.AreEqual(rest.b, shown.b, 1e-3f);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
