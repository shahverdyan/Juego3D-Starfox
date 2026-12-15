using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class MeteorFragmentTests
{
    GameObject root;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Shatter test");
        root.transform.position = new Vector3(700, 300, 500);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(root);

    GameObject Child(string name, int layer, float z)
    {
        var go = new GameObject(name) { layer = layer };
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = Vector3.forward * z;
        return go;
    }

    MeteorFragment Chip()
    {
        var shard = Child("Chip", 0, 0).AddComponent<MeteorFragment>();
        shard.Launch(Vector3.forward * 23, .22f);
        Physics.SyncTransforms();
        return shard;
    }

    [TestCase(1f, 6)]
    [TestCase(1.25f, 7)]
    public void FinalBeamDisablesHazardAndCreatesOneBurst(float radius, int shots)
    {
        var rock = Child("Meteor", Layers.Hazard, 5).AddComponent<RockHazard>();
        var sphere = rock.GetComponent<SphereCollider>();
        sphere.radius = radius;
        var model = Child("Crust", Layers.Hazard, 5);
        model.transform.SetParent(rock.transform);
        model.AddComponent<MeshRenderer>().sharedMaterial =
            AssetDatabase.LoadAssetAtPath<Material>("Assets/OrbitalWorld/Alloy.mat");
        var mesh = TestUtil.LoadPrefab("Assets/OrbitalWorld/Models/BasaltChip.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
        rock.ReplaceVisual(model.transform, mesh);
        Physics.SyncTransforms();
        for (int i = 1; i < shots; i++)
        {
            Assert.IsFalse(rock.LaserHit(root.transform));
            Assert.AreEqual(shots - i, rock.HitsLeft);
            Assert.IsTrue(sphere.enabled);
        }
        Assert.IsTrue(rock.LaserHit(root.transform));
        Assert.IsFalse(rock.gameObject.activeSelf);
        Assert.IsFalse(sphere.enabled);
        Assert.IsFalse(rock.LaserHit(root.transform));
        var debris = root.GetComponentsInChildren<MeteorFragment>();
        Assert.AreEqual(8, debris.Length);
        foreach (var piece in debris)
        {
            Assert.AreSame(mesh, piece.GetComponent<MeshFilter>().sharedMesh);
            Assert.IsNull(piece.GetComponent<RockHazard>());
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void InitialContactRespectsPlayerProtection(bool protectedShip)
    {
        var go = Child("Pilot", Layers.Player, 0);
        go.AddComponent<BoxCollider>();
        var player = TestUtil.Awake(go.AddComponent<PlayerHealth>());
        if (protectedShip) player.Protect(1f);
        var piece = Chip();
        piece.Step(.02f);
        Assert.IsTrue(piece.Finished);
        Assert.AreEqual(protectedShip ? 100 : 88, player.Shield);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SweptHitDamagesEnemyOnlyOnceUnlessBlocked(bool blocked)
    {
        var enemy = TestUtil.Awake(Child("Enemy", Layers.Enemy, 3).AddComponent<EnemyHealth>());
        var wing = Child("Wing", Layers.Enemy, 3);
        wing.transform.SetParent(enemy.transform);
        wing.AddComponent<BoxCollider>().isTrigger = true;
        if (blocked) Child("Gate", Layers.Hazard, 1).AddComponent<BoxCollider>().isTrigger = true;
        var piece = Chip();
        piece.Step(.25f);
        Assert.IsTrue(piece.Finished);
        piece.Step(.25f);
        Assert.AreEqual(blocked ? 30 : 10, enemy.Health);
    }

    [Test]
    public void UnspentPieceExpires()
    {
        var piece = Chip();
        for (int i = 0; i < 125; i++) piece.Step(.02f);
        Assert.IsTrue(piece.Finished);
    }
}
