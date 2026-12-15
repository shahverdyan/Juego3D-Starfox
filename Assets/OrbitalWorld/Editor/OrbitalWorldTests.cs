using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class OrbitalWorldTests
{
    Scene scene;
    TileCreator route;

    [SetUp]
    public void Open()
    {
        scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        route = Find<TileCreator>();
    }

    [TearDown]
    public void Close() => EditorSceneManager.ClosePreviewScene(scene);

    T Find<T>() where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    [Test]
    public void MainCameraHasOneFieldAndTwoSwiftModels()
    {
        var camera = Find<Camera>();
        var field = Find<OrbitalFlight>();
        Assert.IsTrue(field.transform.IsChildOf(camera.transform));
        var settings = new SerializedObject(field);
        Assert.AreSame(route, settings.FindProperty("route").objectReferenceValue);
        Assert.AreSame(Find<MoveShip>(), settings.FindProperty("pilot").objectReferenceValue);
        Assert.AreSame(Find<RunController>(), settings.FindProperty("run").objectReferenceValue);
        Assert.AreEqual("OrbitalWorld/Horizon", camera.GetComponent<Skybox>().material.shader.name);
        Assert.AreEqual("OrbitalWorld/Starlight", field.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
        var swift = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true))
            .Where(m => m.name == "Swift" && m.sharedMesh && m.GetComponent<Renderer>().enabled).ToList();
        Assert.AreEqual(2, swift.Count);
        Assert.AreSame(swift[0].sharedMesh, swift[1].sharedMesh);
    }

    [Test]
    public void SceneryIsSeparateFromGameplay()
    {
        Assert.IsNull(route.SceneryAt(-1));
        Assert.IsNull(route.SceneryAt(route.Count));
        for (int i = 0; i < route.Count; ++i)
        {
            var art = route.SceneryAt(i);
            Assert.IsTrue(art, $"Missing scenery {i+1}");
            Assert.AreEqual(Vector3.zero, art.transform.localPosition, art.name);
            Assert.IsEmpty(art.GetComponentsInChildren<Collider>(true), art.name);
            Assert.IsEmpty(art.GetComponentsInChildren<WaveTrigger>(true), art.name);
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(art.gameObject));
        }
    }

    [Test]
    public void EachSectorHasItsOwnSceneryAndTheChamberIsIndependent()
    {
        Assert.AreEqual(16, route.Count);
        Assert.AreEqual(route.Count, Enumerable.Range(0, route.Count).Select(route.SceneryAt).Distinct().Count());
        var chamber = new SerializedObject(route).FindProperty("reactorChamber").objectReferenceValue as GameObject;
        Assert.IsTrue(chamber && chamber.activeSelf);
        Assert.IsEmpty(chamber.GetComponentsInChildren<Collider>(true));
        Assert.IsEmpty(chamber.GetComponentsInChildren<OrbitalSection>(true));
        Assert.IsEmpty(chamber.GetComponentsInChildren<WaveTrigger>(true));
        Assert.AreEqual(3, chamber.GetComponentsInChildren<OrbitalMachine>().Length);
        foreach (var piece in chamber.GetComponentsInChildren<MeshFilter>())
        {
            Assert.IsTrue(piece.sharedMesh, piece.name);
            Assert.IsTrue(piece.GetComponent<MeshRenderer>().sharedMaterial, piece.name);
            Assert.Greater(piece.transform.localPosition.z, 0, piece.name);
        }
    }

    [Test]
    public void DensityFollowsTheLocalGalleryAndStopsInTheArena()
    {
        const float inside = .08f;
        Assert.Greater(OrbitalFlight.Density(route, 120, inside, out _), .8f);
        Assert.AreEqual(inside, OrbitalFlight.Density(route, 242, inside, out var zone), .001f);
        Assert.Greater(zone.x, route.StartZ(1));
        Assert.Less(zone.y, route.StartZ(2));
        Assert.Greater(OrbitalFlight.Density(route, 320, inside, out _), .8f);
        Assert.Less(OrbitalFlight.Density(route, 901, inside, out _), .8f);
        Assert.AreEqual(0, OrbitalFlight.Density(route, route.StartZ(route.Count), inside, out _));
        Assert.AreEqual(0, OrbitalFlight.Density(route, route.StartZ(route.Count)+1, inside, out _));
        Assert.AreEqual(0, OrbitalFlight.Density(route, route.StartZ(0)-1, inside, out _));
    }

    [Test]
    public void LinkingPreservesTheFirstTwoBlocksAndUnreleasedEncounters()
    {
        var slots = new SerializedObject(route).FindProperty("blocks");
        var before = Enumerable.Range(0, route.Count).Select(i =>
            slots.GetArrayElementAtIndex(i).FindPropertyRelative("block").objectReferenceValue).ToArray();
        var missing = new List<string>();
        OrbitalEncounterLinks.Bind(route, missing);
        Assert.AreEqual(0, OrbitalEncounterLinks.Bind(route, new List<string>()));
        slots = new SerializedObject(route).FindProperty("blocks");
        for (int i = 0; i < route.Count; ++i)
        {
            var slot = slots.GetArrayElementAtIndex(i);
            var linked = slot.FindPropertyRelative("block").objectReferenceValue;
            if (i<2 || missing.Contains($"B{i+1:D2}")) Assert.AreEqual(before[i], linked);
            else
            {
                Assert.IsFalse(slot.FindPropertyRelative("mirror").boolValue);
                Assert.AreEqual($"Assets/OrbitalEncounters/Blocks/B{i+1:D2}.prefab", AssetDatabase.GetAssetPath(linked));
            }
        }
    }
}
