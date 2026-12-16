using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using State = BossController.State;

public class BossControllerTests
{
    const float Step = 0.02f;
    // Default cycle: entry 4, warning 0.9, fan 2 volleys 0.45 apart + 0.3 recovery, plates 0.3, exposed 2.5
    // (pressure shots at 0.3, 0.8, 1.3, 1.8, 2.3), rest 0.4.
    const float FanDone = 4f + 0.9f + 0.45f + 0.05f;

    readonly List<Object> spawned = new List<Object>();
    BossController boss;
    EnemyHealth core;
    Collider coreCollider;
    EnemyHitReaction reaction;
    ImpactFeedback coreFeedback;
    EnemyTelegraph telegraph;
    Renderer trim;
    Transform plateL, tempRoot;
    PlayerHealth player;

    T Track<T>(T obj) where T : Object { spawned.Add(obj); return obj; }

    GameObject Child(string name, Transform parent, Vector3 local)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        return go;
    }

    static EnemyHealth Health(GameObject go, int max)
    {
        var health = go.AddComponent<EnemyHealth>();
        var so = new SerializedObject(health);
        so.FindProperty("maxHealth").intValue = max;
        so.ApplyModifiedPropertiesWithoutUndo();
        return TestUtil.Awake(health);
    }

    Transform Plate(string name, Transform parent, float x)
    {
        GameObject plate = Child(name, parent, new Vector3(x, 0f, -1.2f));
        Health(plate, 100000);
        plate.AddComponent<BoxCollider>().isTrigger = true;
        TestUtil.Awake(plate.AddComponent<ArmorPlate>());
        return plate.transform;
    }

    [SetUp]
    public void Build()
    {
        player = Track(TestUtil.AliveShip()).GetComponent<PlayerHealth>();
        tempRoot = Track(new GameObject("TempRoot")).transform;
        var shot = Track(new GameObject("Shot")).AddComponent<EnemyShot>();

        GameObject root = Track(new GameObject("Warden"));
        boss = root.AddComponent<BossController>();
        telegraph = root.AddComponent<EnemyTelegraph>();
        Transform visual = Child("Visual", root.transform, Vector3.zero).transform;
        Transform crown = Child("Crown", visual, Vector3.zero).transform;
        trim = Child("Stripe0", crown, Vector3.up).AddComponent<MeshRenderer>();
        GameObject coreGo = Child("Core", root.transform, Vector3.zero);
        core = Health(coreGo, 1100);
        coreCollider = coreGo.AddComponent<SphereCollider>();
        reaction = TestUtil.Awake(coreGo.AddComponent<EnemyHitReaction>());
        coreFeedback = TestUtil.Awake(coreGo.AddComponent<ImpactFeedback>());
        plateL = Plate("PlateL", root.transform, -0.8f);
        Transform plateR = Plate("PlateR", root.transform, 0.8f);
        Transform muzzle = Child("Muzzle0", root.transform, new Vector3(0f, 0f, -1.5f)).transform;

        var so = new SerializedObject(boss);
        so.FindProperty("core").objectReferenceValue = core;
        so.FindProperty("coreCollider").objectReferenceValue = coreCollider;
        so.FindProperty("crown").objectReferenceValue = crown;
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("telegraph").objectReferenceValue = telegraph;
        so.FindProperty("shotPrefab").objectReferenceValue = shot;
        so.FindProperty("furyRenderers").arraySize = 1;
        so.FindProperty("furyRenderers").GetArrayElementAtIndex(0).objectReferenceValue = trim;
        SerializedProperty plates = so.FindProperty("plates");
        plates.arraySize = 2;
        plates.GetArrayElementAtIndex(0).objectReferenceValue = plateL;
        plates.GetArrayElementAtIndex(1).objectReferenceValue = plateR;
        SerializedProperty muzzles = so.FindProperty("muzzles");
        muzzles.arraySize = 1;
        muzzles.GetArrayElementAtIndex(0).objectReferenceValue = muzzle;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void Clear()
    {
        foreach (Object obj in spawned) if (obj) Object.DestroyImmediate(obj);
        spawned.Clear();
    }

    void Setup() => boss.Setup(player, tempRoot);

    void Run(float seconds)
    {
        for (float t = 0f; t < seconds - 1e-4f; t += Step) boss.Tick(Step);
    }

    // State changes land on the first step past each threshold, so long sequences wait for the state.
    void RunUntil(State state, float max = 30f)
    {
        for (float t = 0f; t < max && boss.Current != state; t += Step) boss.Tick(Step);
        Assert.AreEqual(state, boss.Current);
    }

    [Test]
    public void WaitsUntilSetup()
    {
        Run(10f);
        Assert.AreEqual(State.Waiting, boss.Current);
        Assert.AreEqual(0, tempRoot.childCount);
    }

    [Test]
    public void EntryIsInvulnerableAndEndsAt26()
    {
        Setup();
        Run(2f);
        Assert.AreEqual(State.Entering, boss.Current);
        Assert.IsFalse(coreCollider.enabled);
        Assert.IsFalse(boss.Vulnerable);
        Run(2.1f);
        Assert.AreEqual(26f, boss.transform.position.z, 0.01f);
        Assert.AreEqual(State.Warning, boss.Current);
    }

    [Test]
    public void SetupTwiceDoesNotRestart()
    {
        Setup();
        Run(2f);
        Setup();
        Run(2.1f);
        Assert.AreEqual(State.Warning, boss.Current);
    }

    [Test]
    public void FirstCycleFansThenOpens()
    {
        Setup();
        Run(FanDone);
        Assert.AreEqual(48, boss.ShotsFired); // 2 volleys × 3 rows × 8 slots outside the gap
        Assert.AreEqual(48, tempRoot.childCount);
        Run(0.4f);
        Assert.AreEqual(State.Opening, boss.Current);
    }

    [Test]
    public void CoreColliderOnlyWhileExposed()
    {
        Setup();
        bool sawExposed = false;
        for (float t = 0f; t < 12f; t += Step)
        {
            boss.Tick(Step);
            Assert.AreEqual(boss.Current == State.Exposed, coreCollider.enabled, $"t={t:F2} {boss.Current}");
            Assert.AreEqual(boss.Current == State.Exposed, boss.Vulnerable);
            sawExposed |= boss.Current == State.Exposed;
        }
        Assert.IsTrue(sawExposed);
    }

    [Test]
    public void SecondAttackIsABurstOfFive()
    {
        Setup();
        Run(FanDone);
        Assert.AreEqual(48, boss.ShotsFired);
        RunUntil(State.Resting);
        RunUntil(State.Opening);
        Assert.AreEqual(48 + 5 + 5, boss.ShotsFired); // fan, pressure fire while exposed, burst
    }

    [Test]
    public void FuryShortensWarning()
    {
        Setup();
        core.TakeDamage(550, Vector3.zero);
        Assert.IsTrue(boss.Fury);
        Assert.AreEqual(0.5f, boss.HealthFraction, 1e-4f);
        Run(4.02f);
        Assert.AreEqual(State.Warning, boss.Current);
        Run(0.62f);
        Assert.AreEqual(State.Warning, boss.Current); // 0.9 × 0.75 = 0.675 s
        Run(0.1f);
        Assert.AreEqual(State.Attacking, boss.Current);
        Run(0.45f * 2 + 0.05f);
        Assert.AreEqual(72, boss.ShotsFired); // 3 volleys in fury
    }

    // Calm: one attack per window. Fury: the wall and the burst, each with its warning, before the core opens.
    [TestCase(false, 1)]
    [TestCase(true, 2)]
    public void FuryAttacksTwiceBeforeOpening(bool fury, int attacks)
    {
        Setup();
        if (fury) core.TakeDamage(550, Vector3.zero);
        for (int cycle = 0; cycle < 2; cycle++)
        {
            var seen = new List<State>();
            System.Action<State> note = seen.Add;
            boss.StateChanged += note;
            RunUntil(State.Exposed);
            boss.StateChanged -= note;
            Assert.AreEqual(attacks, seen.Count(s => s == State.Warning), $"warnings, cycle {cycle}");
            Assert.AreEqual(attacks, seen.Count(s => s == State.Attacking), $"attacks, cycle {cycle}");
            RunUntil(State.Resting);
        }
    }

    [Test]
    public void FanIsAWallOfThreeFixedRows()
    {
        player.transform.position = new Vector3(1f, 2.4f, 0f); // hugging the top of the flight box
        Setup();
        Run(4f + 1.1f + 0.1f);
        Assert.AreEqual(24, boss.ShotsFired);
        var rows = new HashSet<float>();
        foreach (Transform shot in tempRoot)
        {
            // Where the shot crosses the player's plane.
            Vector3 dir = shot.forward;
            float t = (player.transform.position.z - shot.position.z) / dir.z;
            rows.Add(Mathf.Round((shot.position.y + dir.y * t) * 10f) / 10f);
        }
        CollectionAssert.AreEquivalent(new[] { -1.8f, 0f, 1.8f }, rows);
    }

    [Test]
    public void ExposedCoreKeepsFiringAtThePlayer()
    {
        Setup();
        RunUntil(State.Exposed);
        int before = boss.ShotsFired;
        player.transform.position = new Vector3(-3f, 2f, 0f);
        Run(2.4f);
        Assert.AreEqual(State.Exposed, boss.Current);
        Assert.AreEqual(before + 5, boss.ShotsFired);
        Transform last = tempRoot.GetChild(tempRoot.childCount - 1);
        Vector3 toPlayer = (player.transform.position - last.position).normalized;
        Assert.Greater(Vector3.Dot(last.forward, toPlayer), 0.999f, "aimed at the player");
    }

    [Test]
    public void FuryPressureFireIsFaster()
    {
        Setup();
        core.TakeDamage(550, Vector3.zero);
        RunUntil(State.Exposed);
        int before = boss.ShotsFired;
        Run(2.42f);
        Assert.AreEqual(before + 7, boss.ShotsFired); // every 0.35 s from 0.3 s
    }

    [Test]
    public void NoPressureFireOnADeadPlayer()
    {
        Setup();
        RunUntil(State.Exposed);
        int before = boss.ShotsFired;
        player.TakeDamage(player.MaxShield, Vector3.zero);
        Run(2f);
        Assert.AreEqual(before, boss.ShotsFired);
    }

    // The wall must be seen leaving the crown: every light that pulsed in the warning fires its share,
    // and no shot appears anywhere else.
    [Test]
    public void FanLeavesFromEveryCrownLight()
    {
        Transform crown = boss.transform.Find("Visual/Crown");
        var so = new SerializedObject(boss);
        SerializedProperty muzzles = so.FindProperty("muzzles");
        muzzles.arraySize = 8;
        for (int i = 0; i < 8; i++)
            muzzles.GetArrayElementAtIndex(i).objectReferenceValue =
                Child($"Light{i}", crown, Quaternion.Euler(0f, 0f, 45f * i) * Vector3.up * 4.65f).transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        Setup();
        for (int i = 0; i < 500 && boss.ShotsFired == 0; i++) boss.Tick(Step);
        Vector3[] shots = tempRoot.GetComponentsInChildren<EnemyShot>().Select(s => s.transform.position).ToArray();
        Assert.AreEqual(24, shots.Length);
        foreach (Transform light in crown.Cast<Transform>().Where(t => t.name.StartsWith("Light")))
            Assert.AreEqual(3, shots.Count(s => Vector3.Distance(s, light.position) < 1e-3f), light.name);
    }

    [Test]
    public void EachFiringMuzzleFlashesOncePerVolley()
    {
        var flash = Track(new GameObject("MuzzleFlash")).AddComponent<ParticleSystem>();
        var so = new SerializedObject(boss);
        so.FindProperty("muzzleFlash").objectReferenceValue = flash;
        so.ApplyModifiedPropertiesWithoutUndo();
        Setup();
        Run(4f + 0.9f + 0.1f); // first fan volley only
        Assert.AreEqual(24, boss.ShotsFired);
        int flashes = 0;
        foreach (Transform child in tempRoot) if (child.GetComponent<ParticleSystem>()) flashes++;
        Assert.AreEqual(1, flashes, "one muzzle in the fixture: one flash, not one per shot");
    }

    // Eight arms, one blast each; then the final blast throws the plates too. Nothing thrown may stay in the boss,
    // which is destroyed while the pieces are still flying.
    [Test]
    public void MeltdownTearsOffEveryArmThenThePlates()
    {
        var effect = Track(new GameObject("Blast")).AddComponent<ParticleSystem>();
        var final = Track(new GameObject("Final")).AddComponent<ParticleSystem>();
        Transform crown = boss.transform.Find("Visual/Crown");
        var so = new SerializedObject(boss);
        so.FindProperty("explosionEffect").objectReferenceValue = effect;
        so.FindProperty("finalEffect").objectReferenceValue = final;
        so.FindProperty("explosions").intValue = 8;
        SerializedProperty muzzles = so.FindProperty("muzzles"), arms = so.FindProperty("arms");
        muzzles.arraySize = arms.arraySize = 8;
        for (int i = 0; i < 8; i++)
        {
            Transform arm = Child($"Arm{i}", crown, Quaternion.Euler(0f, 0f, 45f * i) * Vector3.up * 3f).transform;
            arm.gameObject.AddComponent<SphereCollider>();
            arms.GetArrayElementAtIndex(i).objectReferenceValue = muzzles.GetArrayElementAtIndex(i).objectReferenceValue = arm;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        Setup();
        RunUntil(State.Warning);
        boss.OnCoreDied();

        Run(0.1f);
        Assert.AreEqual(1, Wrecks().Length, "one arm at a time");
        Run(1.6f);
        Assert.AreEqual(8, Wrecks().Length, "all arms gone before the collapse");
        Assert.AreEqual(8, Effects("Blast"));
        Assert.AreEqual(0, Effects("Final"));
        Run(0.4f);
        Assert.AreEqual(1, Effects("Final"));
        Assert.IsTrue(Wrecks().Any(w => w.transform == plateL), "plates fly off in the final blast");
        foreach (Wreckage piece in Wrecks())
        {
            Assert.IsFalse(piece.transform.IsChildOf(boss.transform), piece.name);
            Assert.IsTrue(piece.GetComponentsInChildren<Collider>(true).All(c => !c.enabled), "debris must not stop lasers");
        }
    }

    Wreckage[] Wrecks() => tempRoot.GetComponentsInChildren<Wreckage>(true);

    int Effects(string name) => tempRoot.Cast<Transform>().Count(t => t.name.StartsWith(name) && t.GetComponent<ParticleSystem>());

    [Test]
    public void NoWarningWhenThePlayerDiesDuringEntry()
    {
        var states = new List<State>();
        boss.StateChanged += states.Add;
        Setup();
        Run(2f);
        player.TakeDamage(player.MaxShield, Vector3.zero);
        Run(3f);
        CollectionAssert.DoesNotContain(states, State.Warning);
        Assert.AreEqual(State.Resting, boss.Current);
    }

    [Test]
    public void CoreGlowsBrighterWhileExposed()
    {
        reaction.RestColor = new Color(3f, 1.4f, 0.3f); // the Warden's orange core
        Setup();
        RunUntil(State.Warning);
        float calm = reaction.RestColor.maxColorComponent;
        RunUntil(State.Exposed);
        Assert.Greater(reaction.RestColor.maxColorComponent, calm * 1.5f);
        RunUntil(State.Closing);
        Assert.AreEqual(calm, reaction.RestColor.maxColorComponent, 1e-3f);
    }

    [Test]
    public void ExposedGlowStaysRedInFury()
    {
        Setup();
        core.TakeDamage(550, Vector3.zero);
        RunUntil(State.Exposed);
        Color glow = reaction.RestColor;
        Assert.Greater(glow.r, glow.g * 10f, "still saturated red");
        Assert.Greater(glow.maxColorComponent, new SerializedObject(boss).FindProperty("furyCoreColor").colorValue.maxColorComponent * 1.5f);
    }

    [Test]
    public void HealthIsReadEvenIfTheCoreWakesAfterSetup()
    {
        // As if A instantiated the boss under an inactive parent: the core's Awake has not run yet.
        typeof(EnemyHealth).GetProperty("Health").SetValue(core, 0);
        Setup();
        TestUtil.Awake(core);
        Run(0.1f);
        core.TakeDamage(550, Vector3.zero);
        Assert.AreEqual(0.5f, boss.HealthFraction, 1e-4f);
        Assert.IsTrue(boss.Fury);
    }

    [Test]
    public void AHitchFiresOneVolleyPerFrame()
    {
        Setup();
        core.TakeDamage(550, Vector3.zero); // fury: 3 volleys
        RunUntil(State.Attacking);
        Assert.AreEqual(24, boss.ShotsFired);
        boss.Tick(1f); // a one-second freeze
        Assert.AreEqual(48, boss.ShotsFired, "the missed volleys do not land together");
        boss.Tick(Step);
        Assert.AreEqual(72, boss.ShotsFired);
    }

    [Test]
    public void NoShotsWhilePlayerDestroyed()
    {
        Setup();
        Run(4.5f);
        Assert.AreEqual(State.Warning, boss.Current);
        player.TakeDamage(player.MaxShield, Vector3.zero);
        Run(10f);
        Assert.AreEqual(0, boss.ShotsFired);
        Assert.AreEqual(State.Resting, boss.Current);
    }

    [Test]
    public void DefeatedFiresOnceAfterTheFinalBlast()
    {
        Setup();
        Run(4f);
        int count = 0;
        boss.Defeated += () => count++;
        boss.OnCoreDied();
        Assert.AreEqual(State.Dying, boss.Current);
        Assert.IsTrue(player.Protected);
        Assert.AreEqual(0f, boss.HealthFraction);
        Transform visual = boss.transform.Find("Visual");
        Run(2.1f);
        Assert.IsFalse(visual.gameObject.activeSelf, "final blast at 2 s");
        Assert.AreEqual(0, count, "victory waits so the blast is seen and heard");
        Run(1.5f);
        Assert.AreEqual(1, count);
        boss.OnCoreDied();
        Run(5f);
        Assert.AreEqual(1, count);
        Assert.AreEqual(State.Defeated, boss.Current);
    }

    [Test]
    public void CoreDeathDuringOpeningStillDefeatsOnce()
    {
        Setup();
        Run(FanDone + 0.4f);
        Assert.AreEqual(State.Opening, boss.Current);
        int count = 0;
        boss.Defeated += () => count++;
        boss.OnCoreDied();
        Run(3.6f);
        Assert.AreEqual(1, count);
        Assert.AreEqual(State.Defeated, boss.Current);
        Assert.IsFalse(coreCollider.enabled);
    }

    [Test]
    public void DestroyMidCycleIsSilent()
    {
        Setup();
        Run(FanDone + 1f);
        Assert.AreEqual(State.Exposed, boss.Current);
        Object.DestroyImmediate(boss);
        var died = (Delegate)typeof(EnemyHealth).GetField("Died", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(core);
        Assert.DoesNotThrow(() => died?.DynamicInvoke());
    }

    [Test]
    public void FuryTurnsTheCoreAndCrownRed()
    {
        Setup();
        Run(1f);
        Color calmCore = reaction.RestColor, calmTips = telegraph.IdleColor;
        core.TakeDamage(549, Vector3.zero);
        Run(0.1f);
        Assert.AreEqual(calmCore, reaction.RestColor, "not yet below half");
        core.TakeDamage(1, Vector3.zero);
        Run(0.1f);
        var so = new SerializedObject(boss);
        Assert.AreEqual(so.FindProperty("furyCoreColor").colorValue, reaction.RestColor);
        Assert.AreEqual(so.FindProperty("furyTipColor").colorValue, telegraph.IdleColor);
        Assert.AreNotEqual(calmTips, telegraph.IdleColor);
        Assert.Greater(reaction.RestColor.r, reaction.RestColor.g * 10f, "saturated red, not orange");
        Assert.Greater(telegraph.IdleColor.maxColorComponent, calmTips.maxColorComponent, "tips glow brighter");

        var block = new MaterialPropertyBlock();
        trim.GetPropertyBlock(block);
        Color want = so.FindProperty("furyTrimColor").colorValue, got = block.GetColor("_BaseColor");
        Assert.AreEqual(want.r, got.r, 1e-3f);
        Assert.AreEqual(want.g, got.g, 1e-3f);
        Assert.AreEqual(want.b, got.b, 1e-3f);
    }

    [Test]
    public void FurySpinsTheCrownFaster()
    {
        Setup();
        Run(4.02f + 0.2f); // in Warning, alert spin
        Transform crown = boss.transform.Find("Visual/Crown");
        float before = crown.localEulerAngles.z;
        boss.Tick(0.1f);
        float calm = Mathf.DeltaAngle(before, crown.localEulerAngles.z);
        core.TakeDamage(550, Vector3.zero);
        boss.Tick(0.01f);
        before = crown.localEulerAngles.z;
        boss.Tick(0.1f);
        float fury = Mathf.DeltaAngle(before, crown.localEulerAngles.z);
        Assert.Greater(fury, calm * 1.3f);
    }

    [Test]
    public void CoreHitGivesItsOwnFeedback()
    {
        Assert.IsTrue(core.TakeDamage(10, Vector3.zero));
        Assert.AreEqual(1, coreFeedback.Hits);
        Assert.AreEqual(0, plateL.GetComponent<ArmorPlate>().Blocks);
    }

    [Test]
    public void PlateBlocksWithoutDamagingCore()
    {
        var plate = plateL.GetComponent<EnemyHealth>();
        Assert.IsTrue(plate.TakeDamage(10, Vector3.zero));
        Assert.AreEqual(1, plateL.GetComponent<ArmorPlate>().Blocks);
        Assert.AreEqual(1100, core.Health);
        Assert.AreEqual(0, coreFeedback.Hits);
    }
}
