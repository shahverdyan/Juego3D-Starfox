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
    public void MenuUsesTheFlightMeteorsAndCurrentArtCredits()
    {
        var ui = new SerializedObject(Find<GameUI>());
        var showcase = (Transform)ui.FindProperty("showcase").objectReferenceValue;
        var settings = (OrbitalObstacleMotion.Settings)new SerializedObject(Find<TileCreator>())
            .FindProperty("obstacles").boxedValue;
        var rocks = showcase.Cast<Transform>().Where(t => t.name.StartsWith("Cobalt meteor")).ToArray();
        Assert.AreEqual(7, rocks.Length);
        foreach (var rock in rocks)
        {
            var mesh = rock.GetComponentInChildren<MeshFilter>(true);
            CollectionAssert.Contains(settings.meteors, mesh.sharedMesh);
            Assert.AreEqual(settings.alloy, mesh.GetComponent<MeshRenderer>().sharedMaterial);
        }
        var credits = (GameObject)ui.FindProperty("credits").objectReferenceValue;
        var lines = credits.GetComponentsInChildren<Text>(true);
        Assert.IsFalse(lines.Any(line => line.text.Contains("AsteroidRunner")));
        Assert.IsTrue(lines.Any(line => line.text.Contains("Swift")));
    }

    [Test]
    public void HudUsesReadableLabelsAndSharpHorizontalGauges()
    {
        var ui = new SerializedObject(Find<GameUI>());
        var hud = (Canvas)ui.FindProperty("hud").objectReferenceValue;
        Assert.IsTrue(hud.pixelPerfect);
        var labels = hud.GetComponentsInChildren<Text>(true);
        foreach (var name in new[] { "Shield", "Value", "Lives and laser", "Charges" })
        {
            var label = labels.Single(t => t.name == name);
            Assert.IsFalse(label.resizeTextForBestFit);
            Assert.GreaterOrEqual(label.fontSize, 17);
        }
        var bars = hud.GetComponentsInChildren<Image>(true);
        foreach (var name in new[] { "Shield charge", "Roll charge", "Core integrity" })
        {
            var bar = bars.Single(b => b.name == name);
            Assert.AreEqual(Image.Type.Filled, bar.type);
            Assert.AreEqual(Image.FillMethod.Horizontal, bar.fillMethod);
            Assert.AreEqual(FilterMode.Point, bar.sprite.texture.filterMode);
        }
    }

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
            if (i < 2) continue;
            Assert.AreEqual(EncounterBuilder.BlockPath(i + 1), AssetDatabase.GetAssetPath(prefab));
            Assert.IsFalse(blocks.GetArrayElementAtIndex(i).FindPropertyRelative("mirror").boolValue);
        }
    }

    [TestCase(0f, 0)]
    [TestCase(899.9f, 0)]
    [TestCase(900f, 1)]
    [TestCase(1799.9f, 1)]
    [TestCase(1800f, 2)]
    [TestCase(2399.9f, 2)]
    [TestCase(2400f, 2)]
    public void DeathReturnsToTheLastCrossedCheckpoint(float z, int expected)
    {
        Assert.AreEqual(expected, Find<RunController>().CheckpointAt(z));
    }

    [Test]
    public void RouteStripTracksBothCheckpointsAndRewindsOnRespawn()
    {
        var ui = new SerializedObject(Find<GameUI>());
        var hud = (Canvas)ui.FindProperty("hud").objectReferenceValue;
        var fill = (Image)ui.FindProperty("progress").objectReferenceValue;
        var font = ((Text)ui.FindProperty("sector").objectReferenceValue).font;
        var bar = new FlightProgress(hud, fill, font, 6, 12, 16);
        var track = (RectTransform)fill.transform.parent;
        var marker = (RectTransform)track.Find("Pilot");
        foreach (var (name, fraction) in new[] { ("INICIO", 0f), ("CP 1", .375f), ("CP 2", .75f),
            ("WARDEN", 1f), ("CP 2", .75f), ("CP 1", .375f), ("INICIO", 0f) })
        {
            bar.SetPosition(fraction);
            Assert.AreEqual(fraction * track.rect.width, fill.rectTransform.rect.width, .01f);
            Assert.AreEqual(fraction, ((RectTransform)track.Find(name)).anchorMin.x);
            Assert.AreEqual(fraction, marker.anchorMin.x);
            Assert.AreEqual(fraction, marker.anchorMax.x);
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
            "bossPanel", "bossHealth", "bossStatus", "selectSound", "victorySound", "defeatSound",
            "notice", "noticeTitle", "noticeHint" })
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

    [TestCase(824f, 0f)]
    [TestCase(1724f, 900f)]
    [TestCase(2364f, 1800f)]
    public void RespawnCannotInterpolateFromThePreviousSector(float impact, float checkpoint)
    {
        var ship = TestUtil.Awake(Find<MoveShip>());
        var body = ship.GetComponent<Rigidbody>();
        ship.enabled = false;
        body.position = Vector3.forward * impact;
        ship.RestartAt(checkpoint, 2400f);

        Assert.AreEqual(RigidbodyInterpolation.None, body.interpolation);
        Assert.AreEqual(checkpoint, ship.RailZ);
        Assert.AreEqual(Vector3.forward * checkpoint, ship.transform.position);
    }

    [Test]
    public void OnlyPassedHazardsLoseTheirColliders()
    {
        var block = new GameObject("Test block");
        try
        {
            var tracker = block.AddComponent<TileDestroy>();
            var rock = new GameObject("Rock");
            rock.transform.SetParent(block.transform);
            rock.transform.position = Vector3.back;
            var sphere = rock.AddComponent<RockHazard>().GetComponent<Collider>();
            var gate = new GameObject("Gate");
            gate.transform.SetParent(block.transform);
            gate.transform.position = Vector3.forward;
            var beam = gate.AddComponent<SolidHazard>().GetComponent<Collider>();
            var trigger = block.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            tracker.Track(null, null);
            tracker.RetirePassedHazards(0f);
            Assert.IsFalse(sphere.enabled);
            Assert.IsTrue(beam.enabled);
            tracker.RetirePassedHazards(2f);
            Assert.IsFalse(beam.enabled);
            Assert.IsTrue(trigger.enabled);
        }
        finally
        {
            Object.DestroyImmediate(block);
        }
    }

    [Test]
    public void SightConfirmsOnlyDamagingShots()
    {
        var aim = Find<ShipAim>();
        var settings = new SerializedObject(aim);
        var marker = (RectTransform)settings.FindProperty("hitMarker").objectReferenceValue;
        var brackets = settings.FindProperty("brackets");
        Assert.Greater(brackets.arraySize, 0);
        for (int i = 0; i < brackets.arraySize; i++)
            Assert.IsInstanceOf<Graphic>(brackets.GetArrayElementAtIndex(i).objectReferenceValue);

        aim.ConfirmShot(true, false);
        Assert.IsTrue(marker.gameObject.activeSelf);
        aim.ConfirmShot(false, true);
        Assert.IsFalse(marker.gameObject.activeSelf);
        aim.ConfirmShot(false, false, true);
        Assert.IsFalse(marker.gameObject.activeSelf);
    }

    [Test]
    public void RecoilMovesOnlyTheHullAndContactEffectsShareOneRing()
    {
        var weapons = new SerializedObject(Find<PlayerWeapons>());
        var visuals = new SerializedObject(Find<ShipVisuals>());
        var hull = (Transform)visuals.FindProperty("hullModel").objectReferenceValue;
        var muzzle = (Transform)weapons.FindProperty("muzzle").objectReferenceValue;
        Assert.IsNotNull(hull);
        Assert.IsFalse(muzzle.IsChildOf(hull));
        Assert.IsFalse(Find<MoveShip>().transform.IsChildOf(hull));
        var pulse = (ContactPulse)weapons.FindProperty("contactPulse").objectReferenceValue;
        var feedback = new SerializedObject(Find<FlightFeedback>());
        Assert.AreEqual(pulse, feedback.FindProperty("pulse").objectReferenceValue);
        var ring = pulse.GetComponent<LineRenderer>();
        Assert.IsTrue(ring.loop && !ring.useWorldSpace && ring.sharedMaterial);
    }

    [Test]
    public void TwinLaserKeepsCentreAimAndFitsBothRaysOnBankedScoutWings()
    {
        var scout = Object.Instantiate(TestUtil.LoadPrefab(Phase2BBuilder.ScoutPath));
        try
        {
            var box = scout.GetComponent<BoxCollider>();
            var gun = new SerializedObject(Find<PlayerWeapons>());
            Vector3 offset = Vector3.right * (gun.FindProperty("muzzleSpacing").floatValue * .5f);
            Vector3 muzzle = new Vector3(3f, -1.5f, 0f);
            foreach (float bank in new[] { -25f, 0f, 25f })
            {
                scout.transform.SetPositionAndRotation(new Vector3(-2, 1, 18), Quaternion.Euler(0, 0, bank));
                Physics.SyncTransforms();
                Vector3 centre = box.bounds.center;
                Assert.Less(Vector3.Distance(centre, PlayerWeapons.FitScoutAim(box, centre, offset)), .001f);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 wing = scout.transform.TransformPoint(box.center +
                        Vector3.Scale(box.size, new Vector3(side * .48f, .45f, -.5f)));
                    Vector3 aim = PlayerWeapons.FitScoutAim(box, wing, offset);
                    Vector3 direction = (aim - muzzle).normalized;
                    Assert.IsTrue(box.Raycast(new Ray(muzzle - offset, direction), out _, 65f));
                    Assert.IsTrue(box.Raycast(new Ray(muzzle + offset, direction), out _, 65f));
                }
            }
        }
        finally { Object.DestroyImmediate(scout); }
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
