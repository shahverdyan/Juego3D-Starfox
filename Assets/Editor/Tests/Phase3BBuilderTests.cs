using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class Phase3BBuilderTests
{
    const int PickupLayer = 10;
    readonly List<GameObject> spawned = new List<GameObject>();

    [OneTimeSetUp]
    public void BuildOnce() => Phase3BBuilder.BuildAll(false);

    [TearDown]
    public void TearDown()
    {
        foreach (var go in spawned) if (go) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    static GameObject Load(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab, path);
        return prefab;
    }

    GameObject Place(string path)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Load(path));
        spawned.Add(go);
        Physics.SyncTransforms();
        return go;
    }

    static string Hash(string path)
    {
        using var sha = SHA1.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    [TestCase(Phase3BBuilder.SupplyRingPath, Pickup.Kind.Shield)]
    [TestCase(Phase3BBuilder.LaserUpgradePath, Pickup.Kind.Laser)]
    [TestCase(Phase3BBuilder.BombCellPath, Pickup.Kind.Bomb)]
    public void Pickups_HaveTriggerOnPickupLayer(string path, Pickup.Kind kind)
    {
        GameObject prefab = Load(path);
        Assert.AreEqual(PickupLayer, prefab.layer);
        var sphere = prefab.GetComponent<SphereCollider>();
        Assert.IsTrue(sphere.isTrigger);
        Assert.GreaterOrEqual(sphere.radius, 0.9f);
        var pickup = prefab.GetComponent<Pickup>();
        Assert.AreEqual(kind, pickup.Type);
        var so = new SerializedObject(pickup);
        Assert.IsNotNull(so.FindProperty("burst").objectReferenceValue, "burst");
        Assert.IsNotNull(so.FindProperty("collectClip").objectReferenceValue, "collectClip");
        Assert.IsNotNull(so.FindProperty("noEffectClip").objectReferenceValue, "noEffectClip");
        Assert.IsNotNull(so.FindProperty("visual").objectReferenceValue, "visual");
        Assert.IsTrue(prefab.GetComponent<Rigidbody>().isKinematic);
    }

    [TestCase(Phase3BBuilder.GateHighPath, 0.1f, 2.3f)]
    [TestCase(Phase3BBuilder.GateLowPath, -2.3f, -0.1f)]
    public void Gates_OpeningIsClear(string path, float bandMin, float bandMax)
    {
        Bounds[] solids = Place(path).GetComponentsInChildren<BoxCollider>().Select(c => c.bounds).ToArray();
        Assert.IsNotEmpty(solids);
        for (float x = -4f; x <= 4f; x += 0.25f)
        for (float y = -2.5f; y <= 2.5f; y += 0.25f)
        {
            var point = new Vector3(x, y, 0f);
            bool inBand = y > bandMin + 1e-3f && y < bandMax - 1e-3f;
            bool blocked = solids.Any(b => b.Contains(point));
            if (inBand) Assert.IsFalse(blocked, $"opening blocked at {point}");
            else if (y < bandMin - 1e-3f || y > bandMax + 1e-3f) Assert.IsTrue(blocked, $"gap outside opening at {point}");
        }
    }

    [TestCase(Phase3BBuilder.GateHighPath)]
    [TestCase(Phase3BBuilder.GateLowPath)]
    [TestCase(Phase3BBuilder.HazardPillarPath)]
    public void Hazards_EveryColliderHasVisibleMesh(string path)
    {
        foreach (BoxCollider box in Place(path).GetComponentsInChildren<BoxCollider>())
        {
            Assert.IsTrue(box.isTrigger, box.name);
            Assert.AreEqual(7, box.gameObject.layer, box.name);
            Assert.IsNotNull(box.GetComponent<SolidHazard>(), box.name);
            Renderer visible = box.GetComponentsInChildren<Renderer>().FirstOrDefault();
            Assert.IsNotNull(visible, $"{box.name} has no mesh");
            Assert.That(Vector3.Distance(visible.bounds.size, box.bounds.size), Is.LessThan(0.05f), $"{box.name} volume != mesh");
        }
    }

    [Test]
    public void Arch_TriggerCoversFlightBox()
    {
        GameObject arch = Place(Phase3BBuilder.CheckpointArchPath);
        Collider[] colliders = arch.GetComponentsInChildren<Collider>();
        Assert.AreEqual(1, colliders.Length, "only the crossing trigger");
        Bounds b = colliders[0].bounds;
        Assert.IsTrue(colliders[0].isTrigger);
        Assert.IsTrue(b.Contains(new Vector3(4.5f, 3f, 0f)) && b.Contains(new Vector3(-4.5f, -3f, 0f)));
        var so = new SerializedObject(arch.GetComponent<CheckpointArch>());
        Assert.IsNotNull(so.FindProperty("wave").objectReferenceValue, "wave");
        Assert.IsNotNull(so.FindProperty("crossClip").objectReferenceValue, "crossClip");
        Assert.Greater(so.FindProperty("lights").arraySize, 0, "lights");
        Assert.AreEqual(Vector3.one, ((Transform)so.FindProperty("wave").objectReferenceValue).localScale);
    }

    [Test]
    public void Builder_Phase3IsIdempotent()
    {
        string[] paths = Phase3BBuilder.GeneratedPrefabs;
        var before = paths.ToDictionary(p => p, Hash);
        Phase3BBuilder.BuildAll(false);
        foreach (string p in paths) Assert.AreEqual(before[p], Hash(p), p);
    }
}
