using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static TestUtil;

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

    [Test]
    public void WardenIsWired()
    {
        var boss = Warden().GetComponent<BossController>();
        Assert.IsNotNull(boss);
        var so = new SerializedObject(boss);
        var core = (EnemyHealth)so.FindProperty("core").objectReferenceValue;
        Assert.IsNotNull(core);
        Assert.AreEqual(1800, new SerializedObject(core).FindProperty("maxHealth").intValue);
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
        Assert.AreEqual(BlastBuilder.ArmBlastPath, AssetDatabase.GetAssetPath(so.FindProperty("explosionEffect").objectReferenceValue));
        Assert.AreEqual(BlastBuilder.OverloadPath, AssetDatabase.GetAssetPath(so.FindProperty("overloadEffect").objectReferenceValue));
        Assert.AreEqual(BlastBuilder.MeltdownPath, AssetDatabase.GetAssetPath(so.FindProperty("finalEffect").objectReferenceValue));
        Assert.AreEqual(8, so.FindProperty("explosions").intValue);
        SerializedProperty arms = so.FindProperty("arms");
        Assert.AreEqual(8, arms.arraySize);
        for (int i = 0; i < 8; i++)
            Assert.AreSame(arms.GetArrayElementAtIndex(i).objectReferenceValue,
                ((Transform)muzzles.GetArrayElementAtIndex(i).objectReferenceValue).parent, "each light belongs to its arm");
        Assert.AreEqual(26f, so.FindProperty("holdZ").floatValue);
        Assert.AreEqual(0.9f, so.FindProperty("warnTime").floatValue, 1e-4f);
        Assert.AreEqual(0.3f, so.FindProperty("plateTime").floatValue, 1e-4f);
        Assert.AreEqual(1.7f, so.FindProperty("exposedTime").floatValue, 1e-4f);
        Assert.AreEqual(2, so.FindProperty("furyAttacks").intValue);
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
            Assert.IsNotNull(Ref(plate, "blockEffect"));
            Assert.IsNotNull(Ref(plate, "blockClip"));
            Assert.IsNotNull(Ref(plate, "visual"));
            Assert.AreSame(plate.GetComponent<AudioSource>(), Ref(plate, "voice"), "own source: no shared pitch");
        }
    }

    [Test]
    public void CoreHitsHaveTheirOwnSparkAndSound()
    {
        var core = (EnemyHealth)Ref(Warden().GetComponent<BossController>(), "core");
        var feedback = core.GetComponent<ImpactFeedback>();
        Assert.IsNotNull(feedback);
        Assert.AreSame(core.GetComponent<AudioSource>(), Ref(feedback, "voice"));
        Assert.AreEqual(BossSounds.CoreHitPath, AssetDatabase.GetAssetPath(Ref(feedback, "clip")));
        Assert.AreEqual(Phase4BBuilder.CoreSparkPath, AssetDatabase.GetAssetPath(Ref(feedback, "effect")));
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
        var visual = (Transform)Ref(Warden().GetComponent<BossController>(), "visual");
        Assert.IsEmpty(visual.GetComponentsInChildren<Collider>(true));
        Assert.IsEmpty(visual.GetComponentsInChildren<MonoBehaviour>(true));
    }

    static string MeshFile(MeshFilter f) => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(f.sharedMesh));

    // Bounds of a mesh measured in the boss's own space.
    static Bounds InBoss(MeshFilter filter)
    {
        Bounds local = filter.sharedMesh.bounds;
        Transform boss = Warden().transform;
        var result = new Bounds(boss.InverseTransformPoint(filter.transform.TransformPoint(local.min)), Vector3.zero);
        result.Encapsulate(boss.InverseTransformPoint(filter.transform.TransformPoint(local.max)));
        return result;
    }

    [Test]
    public void Warden_UsesOrbitalMeshes()
    {
        var filters = Warden().GetComponentsInChildren<MeshFilter>(true).Where(f => !f.name.StartsWith("Tip")).ToArray();
        Assert.IsTrue(filters.All(f => f.sharedMesh), "missing mesh");
        var count = filters.GroupBy(MeshFile).ToDictionary(g => g.Key, g => g.Count());
        CollectionAssert.AreEquivalent(new[] { "WardenBeam", "WardenStripe", "WardenShell", "WardenRim", "WardenPlate", "WardenCore" }, count.Keys);
        Assert.AreEqual(8, count["WardenBeam"]);
        Assert.AreEqual(8, count["WardenStripe"]);
        Assert.AreEqual(2, count["WardenPlate"]);
    }

    [Test]
    public void ClosedPlatesCoverTheCore()
    {
        var plates = Warden().GetComponentsInChildren<MeshFilter>(true).Where(f => MeshFile(f) == "WardenPlate")
            .Select(InBoss).OrderBy(b => b.center.x).ToArray();
        Assert.AreEqual(2, plates.Length);
        Assert.Less(plates[1].min.x - plates[0].max.x, 0.02f, "centre gap");
        foreach (Bounds plate in plates)
        {
            Assert.GreaterOrEqual(plate.max.y, 1.1f);
            Assert.LessOrEqual(plate.min.y, -1.1f);
            Assert.Less(plate.min.z, -1.3f, "detail faces the ship");
            Assert.Less(plate.max.z, -1f, "in front of the core");
        }
        Assert.LessOrEqual(plates[0].min.x, -1.1f);
        Assert.GreaterOrEqual(plates[1].max.x, 1.1f);
    }

    // BossController repaints this trim in fury through its base colour, which the shared hull shader lacks.
    [Test]
    public void FuryTrimKeepsARecolourableMaterial()
    {
        SerializedProperty trim = new SerializedObject(Warden().GetComponent<BossController>()).FindProperty("furyRenderers");
        Assert.AreEqual(9, trim.arraySize);
        for (int i = 0; i < trim.arraySize; i++)
            Assert.IsTrue(((Renderer)trim.GetArrayElementAtIndex(i).objectReferenceValue).sharedMaterial.HasProperty("_BaseColor"));
    }

    [Test]
    public void CoreFlashReturnsToItsGlow()
    {
        var core = (EnemyHealth)Ref(Warden().GetComponent<BossController>(), "core");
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
