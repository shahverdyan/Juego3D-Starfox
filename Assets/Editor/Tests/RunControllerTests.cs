using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class RunControllerTests
{
    Scene scene;
    GameObject[] roots;

    [SetUp]
    public void Open()
    {
        scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        roots = scene.GetRootGameObjects();
    }

    [TearDown]
    public void Close() => EditorSceneManager.ClosePreviewScene(scene);

    T Find<T>() where T : Component =>
        roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    [Test]
    public void RouteUsesSixteenPrefabsAndTwoCheckpoints()
    {
        var route = Find<TileCreator>();
        var run = new SerializedObject(Find<RunController>());
        Assert.IsFalse(Find<CombatWave>().isActiveAndEnabled);
        Assert.AreEqual(route, run.FindProperty("route").objectReferenceValue);
        Assert.AreEqual(0, ((Transform)run.FindProperty("tempRoot").objectReferenceValue).childCount);
        Assert.AreEqual(3, run.FindProperty("startingLives").intValue);
        Assert.IsInstanceOf<CheckpointArch>(run.FindProperty("arch").objectReferenceValue);
        Assert.AreEqual(0f, route.StartZ(0));
        Assert.AreEqual(900f, route.StartZ(run.FindProperty("firstCheckpoint").intValue));
        Assert.AreEqual(1800f, route.StartZ(run.FindProperty("secondCheckpoint").intValue));
        Assert.AreEqual(2400f, route.StartZ(route.Count));

        var blocks = new SerializedObject(route).FindProperty("blocks");
        Assert.AreEqual(16, blocks.arraySize);
        for (int i = 0; i < blocks.arraySize; i++)
        {
            var prefab = blocks.GetArrayElementAtIndex(i).FindPropertyRelative("block").objectReferenceValue;
            Assert.IsInstanceOf<LevelBlock>(prefab, $"Block {i}");
            Assert.IsTrue(PrefabUtility.IsPartOfPrefabAsset(prefab));
        }
    }

    [Test]
    public void MenuUsesOnlyTheMainCamera()
    {
        // FBX scenery can also import cameras that draw over the menu after Main Camera.
        var camera = Find<Camera>();
        Assert.IsTrue(camera.enabled && camera.CompareTag("MainCamera"));
        Assert.AreSame(camera.gameObject, Find<AudioListener>().gameObject);
    }

    [Test]
    public void MainSceneHasOneListenerAndOneInputSystemWithMouseAndKeyboard()
    {
        Assert.IsTrue(Find<AudioListener>().enabled);
        var music = Find<AudioListener>().GetComponent<AudioSource>();
        Assert.IsTrue(music.loop && music.playOnAwake && music.clip);
        var input = Find<EventSystem>().GetComponent<InputSystemUIInputModule>();
        Assert.IsNotNull(input.point.action);
        Assert.IsNotNull(input.leftClick.action);
        Assert.IsNotNull(input.move.action);
        Assert.IsNotNull(input.submit.action);
        CollectionAssert.AreEqual(new[] { scene.path },
            EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));
    }

    [Test]
    public void WardenIsAPrefabAndAllGameScreensAreConnected()
    {
        var run = new SerializedObject(Find<RunController>());
        var warden = run.FindProperty("warden").objectReferenceValue;
        Assert.IsInstanceOf<BossController>(warden);
        Assert.AreEqual("Assets/Prefabs/Boss/Warden.prefab", AssetDatabase.GetAssetPath(warden));
        Assert.IsEmpty(roots.SelectMany(r => r.GetComponentsInChildren<BossController>(true)));
        var ui = Find<GameUI>();
        Assert.AreEqual(ui, run.FindProperty("ui").objectReferenceValue);
        var settings = new SerializedObject(ui);
        foreach (var field in new[] { "menu", "credits", "victory", "defeat", "hud", "fade",
            "bossPanel", "bossHealth", "bossStatus", "selectSound", "victorySound", "defeatSound" })
            Assert.IsNotNull(settings.FindProperty(field).objectReferenceValue, field);
        var buttons = ui.GetComponentsInChildren<Button>(true);
        foreach (var button in buttons)
        {
            var actions = button.onClick;
            Assert.Greater(actions.GetPersistentEventCount(), 0, button.name);
            for (int i = 0; i < actions.GetPersistentEventCount(); i++)
                Assert.IsTrue(actions.GetPersistentTarget(i), button.name);
        }
    }

    [Test]
    public void LaserUpgradeIsCappedAndLostOnReset()
    {
        var health = TestUtil.Awake(Find<PlayerHealth>());
        var weapons = TestUtil.Awake(Find<PlayerWeapons>());
        var settings = new SerializedObject(weapons);
        Assert.AreEqual(0, settings.FindProperty("hitLayers").intValue & LayerMask.GetMask("Pickup"));
        Assert.AreNotSame(settings.FindProperty("trace").objectReferenceValue,
            settings.FindProperty("secondTrace").objectReferenceValue);
        Assert.AreEqual(1, weapons.LaserLevel);
        Assert.IsTrue(Pickup.Apply(Pickup.Kind.Laser, 0, health.gameObject));
        Assert.IsFalse(weapons.UpgradeLaser());
        Assert.AreEqual(2, weapons.LaserLevel);
        Assert.IsTrue(weapons.AddBomb());
        weapons.ResetLoadout();
        Assert.AreEqual(1, weapons.LaserLevel);
        Assert.AreEqual(3, weapons.Bombs);
        health.TakeDamage(health.MaxShield, Vector3.zero);
        Assert.IsFalse(weapons.UpgradeLaser());
    }
}
