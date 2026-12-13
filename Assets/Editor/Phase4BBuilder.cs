using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using static BuilderKit;

// Builds the phase 4B boss from primitives through the Editor API (no hand-edited YAML): the Warden prefab,
// its materials, sounds and plate spark, and the LabBoss test scene. Everything faces -Z, towards the ship.
public static class Phase4BBuilder
{
    public const string BossFolder = "Assets/Prefabs/Boss";
    public const string MaterialFolder = "Assets/Materials/Boss";
    public const string WardenPath = BossFolder + "/Warden.prefab";
    public const string PlateSparkPath = BossFolder + "/PlateSpark.prefab";
    public const string CoreSparkPath = BossFolder + "/CoreSpark.prefab";
    public const string MuzzleFlashPath = BossFolder + "/MuzzleFlash.prefab";
    public const string LabBossPath = "Assets/Scenes/LabBoss.unity";

    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    const string ExplosionPath = "Assets/Prefabs/Combat/TargetBreak.prefab";
    const string SparkSourcePath = "Assets/Prefabs/Combat/PulseHit.prefab";
    const string GraphitePath = "Assets/Materials/Enemies/EnemyGraphite.mat";
    const string IvoryPath = "Assets/Materials/Enemies/EnemyIvory.mat";
    const string StripePath = "Assets/Materials/Level/StripeYellow.mat";
    const int EnemyLayer = Layers.Enemy, CrownBeams = 8;
    const float CrownRadius = 3.2f;
    static readonly Color CoreGlow = Hex("#FF7A1A") * 3f;

    struct Palette { public Material graphite, ivory, stripe, core, tip; }

    [MenuItem("Tools/Brecha/Build Phase-4B")]
    static void BuildFromMenu() => BuildAll(true);

    public static void BuildAllBatch()
    {
        try
        {
            BuildAll(false);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildAll(bool askBeforeOverwrite)
    {
        if (askBeforeOverwrite && File.Exists(WardenPath) && !EditorUtility.DisplayDialog("Brecha · Fase 4B",
                "Se reconstruirán Warden, PlateSpark, CoreSpark y MuzzleFlash (se perderán sus ajustes manuales). SampleScene no se modifica.",
                "Reconstruir", "Cancelar"))
            return;
        if (askBeforeOverwrite && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(BossFolder);
        Directory.CreateDirectory(MaterialFolder);
        BossSounds.WriteAll(BossSounds.Folder); // deterministic bytes
        AssetDatabase.Refresh();

        Palette p = BuildMaterials();
        // Sparks are saved first: Save() must never nest.
        ParticleSystem plateSpark = BuildSpark(PlateSparkPath, "#8FD8FF"); // cold: blocked
        ParticleSystem coreSpark = BuildSpark(CoreSparkPath, "#FFD27A");   // hot: damage
        ParticleSystem muzzleFlash = BuildSpark(MuzzleFlashPath, "#FF8A3A"); // threat orange: a shot leaves
        Save(WardenPath, root => BuildWarden(root, p, plateSpark, coreSpark, muzzleFlash));
        AssetDatabase.SaveAssets();
        BuildLabBoss();
    }

    // ---------- Materials and effects ----------

    static Palette BuildMaterials() => new Palette
    {
        graphite = Asset<Material>(GraphitePath),
        ivory = Asset<Material>(IvoryPath),
        stripe = Asset<Material>(StripePath),
        core = Material(MaterialFolder, "BossCore", Hex("#FF7A1A"), 0f, 0.6f, CoreGlow),
        // EnemyTelegraph drives the tips' emission at runtime; this is only the editor look.
        tip = Material(MaterialFolder, "BossCrownTip", Hex("#FF7A1A"), 0f, 0.5f, Hex("#FF7A1A") * 0.8f),
    };

    static ParticleSystem BuildSpark(string path, string hex)
    {
        if (!File.Exists(path)) AssetDatabase.CopyAsset(SparkSourcePath, path);
        return Save(path, root =>
        {
            var main = root.GetComponent<ParticleSystem>().main;
            main.startColor = Hex(hex);
        }).GetComponent<ParticleSystem>();
    }

    // Each damageable part has its own source: per-hit pitch changes never bend the boss's other sounds.
    static AudioSource Voice(GameObject go, float volume)
    {
        var voice = Get<AudioSource>(go);
        voice.playOnAwake = false;
        voice.spatialBlend = 0.3f;
        voice.volume = volume;
        return voice;
    }

    // ---------- Warden ----------

    static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
        Vector3 euler, Material material) =>
        BuilderKit.Part(type, name, parent, position, scale, euler, material, EnemyLayer);

    static void BuildWarden(GameObject root, Palette p, ParticleSystem plateSpark, ParticleSystem coreSpark, ParticleSystem muzzleFlash)
    {
        root.layer = EnemyLayer;
        foreach (Collider c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
        var body = Get<Rigidbody>(root);
        body.isKinematic = true;
        body.useGravity = false;
        AudioSource voice = Voice(root, 1f);

        Transform visual = Node("Visual", root.transform, Vector3.zero, EnemyLayer).transform;
        Transform crown = Node("Crown", visual, new Vector3(0f, 0f, 0.6f), EnemyLayer).transform;
        var tips = new Renderer[CrownBeams];
        var trim = new Object[CrownBeams + 1];
        for (int i = 0; i < CrownBeams; i++)
        {
            float angle = i * 360f / CrownBeams;
            Vector3 radial = Quaternion.Euler(0f, 0f, angle) * Vector3.up;
            Vector3 euler = new Vector3(0f, 0f, angle);
            Part(PrimitiveType.Cube, $"Beam{i}", crown, radial * CrownRadius, new Vector3(0.38f, 2.4f, 0.38f), euler, p.graphite);
            trim[i] = Part(PrimitiveType.Cube, $"Stripe{i}", crown, radial * (CrownRadius + 0.3f), new Vector3(0.42f, 0.22f, 0.42f), euler, p.stripe);
            tips[i] = Part(PrimitiveType.Sphere, $"Tip{i}", crown, radial * (CrownRadius + 1.45f), Vector3.one * 0.5f, Vector3.zero, p.tip);
        }
        Part(PrimitiveType.Cylinder, "Shell", visual, new Vector3(0f, 0f, 1.4f), new Vector3(5f, 0.2f, 5f), new Vector3(90f, 0f, 0f), p.graphite);
        trim[CrownBeams] = Part(PrimitiveType.Cylinder, "Rim", visual, new Vector3(0f, 0f, 1.55f), new Vector3(5.6f, 0.1f, 5.6f), new Vector3(90f, 0f, 0f), p.ivory);

        // Core: the only damageable part, its collider is enabled only while the plates are open.
        GameObject core = Node("Core", root.transform, Vector3.zero, EnemyLayer);
        Renderer coreMesh = Part(PrimitiveType.Sphere, "CoreMesh", core.transform, Vector3.zero, Vector3.one * 2.2f, Vector3.zero, p.core);
        var coreCollider = Get<SphereCollider>(core);
        coreCollider.isTrigger = true;
        coreCollider.radius = 1.1f;
        coreCollider.center = Vector3.zero;
        coreCollider.enabled = false;
        var coreHealth = Get<EnemyHealth>(core);
        Set(coreHealth, ("maxHealth", 1100), ("destructionEffect", Asset<GameObject>(ExplosionPath).GetComponent<ParticleSystem>()));
        Set(Get<EnemyHitReaction>(core), ("flashRenderers", new Object[] { coreMesh }), ("visual", coreMesh.transform),
            ("restColor", CoreGlow));
        Set(Get<ImpactFeedback>(core), ("effect", coreSpark), ("voice", Voice(core, 0.7f)),
            ("clip", Asset<AudioClip>(BossSounds.CoreHitPath)));

        Transform plateL = BuildPlate(root.transform, "PlateL", -1f, p, plateSpark);
        Transform plateR = BuildPlate(root.transform, "PlateR", 1f, p, plateSpark);

        // Shots leave from the crown lights that pulse in the warning, so warning and shot read as one.
        var muzzles = tips.Select(tip => (Object)tip.transform).ToArray();

        var telegraph = Get<EnemyTelegraph>(root);
        Set(telegraph, ("eyes", tips.Cast<Object>().ToArray()), ("voice", voice), ("warnClip", Asset<AudioClip>(BossSounds.WarnPath)));

        Set(Get<BossController>(root),
            ("core", coreHealth), ("coreCollider", coreCollider), ("plates", new Object[] { plateL, plateR }),
            // Tuned in playtests: closer, shorter and more frequent windows, fire while exposed.
            ("holdZ", 26f), ("warnTime", 0.9f), ("plateTime", 0.3f), ("exposedTime", 2.5f), ("restTime", 0.4f),
            ("pressureGap", 0.5f),
            ("furyRenderers", trim),
            ("crown", crown), ("visual", visual), ("telegraph", telegraph), ("muzzles", muzzles),
            ("shotPrefab", Asset<GameObject>(Phase2BBuilder.ShotPath).GetComponent<EnemyShot>()),
            ("voice", voice), ("enterClip", Asset<AudioClip>(BossSounds.EnterPath)),
            ("openClip", Asset<AudioClip>(BossSounds.OpenPath)), ("shotClip", Asset<AudioClip>(ToneSynth.ShotPath)),
            ("explodeClip", Asset<AudioClip>(BossSounds.ExplodePath)), ("furyClip", Asset<AudioClip>(BossSounds.FuryPath)),
            ("explosionEffect", Asset<GameObject>(ExplosionPath).GetComponent<ParticleSystem>()),
            ("muzzleFlash", muzzleFlash));
    }

    // Two plates cover the core (radius 1.1) edge to edge; BossController slides them 1.6 u outwards.
    static Transform BuildPlate(Transform parent, string name, float side, Palette p, ParticleSystem spark)
    {
        GameObject plate = Node(name, parent, new Vector3(side * 0.75f, 0f, -1.3f), EnemyLayer);
        Transform mesh = Node("Mesh", plate.transform, Vector3.zero, EnemyLayer).transform;
        Part(PrimitiveType.Cube, "Slab", mesh, Vector3.zero, new Vector3(1.5f, 2.8f, 0.35f), Vector3.zero, p.graphite);
        Part(PrimitiveType.Cube, "Edge", mesh, new Vector3(-side * 0.69f, 0f, -0.03f), new Vector3(0.12f, 2.8f, 0.4f), Vector3.zero, p.ivory);
        Part(PrimitiveType.Cube, "Band", mesh, new Vector3(0f, 0.9f, -0.03f), new Vector3(1.5f, 0.18f, 0.4f), Vector3.zero, p.stripe);

        var box = Get<BoxCollider>(plate);
        box.isTrigger = true;
        box.center = Vector3.zero;
        box.size = new Vector3(1.5f, 2.8f, 0.4f);
        Set(Get<EnemyHealth>(plate), ("maxHealth", 100000), ("destructionEffect", null));
        Set(Get<ArmorPlate>(plate), ("blockEffect", spark), ("voice", Voice(plate, 0.7f)),
            ("blockClip", Asset<AudioClip>(BossSounds.BlockPath)), ("visual", mesh));
        return plate.transform;
    }

    // ---------- LabBoss ----------

    static void BuildLabBoss()
    {
        if (!File.Exists(LabBossPath))
        {
            File.Copy(SampleScenePath, LabBossPath);
            AssetDatabase.ImportAsset(LabBossPath, ImportAssetOptions.ForceUpdate);
        }

        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        bool labOpen = previous.Any(s => s.path == LabBossPath);
        if (labOpen) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var scene = EditorSceneManager.OpenScene(LabBossPath, OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (RunController run in roots.SelectMany(r => r.GetComponentsInChildren<RunController>(true))) run.enabled = false;
            foreach (TileCreator tiles in roots.SelectMany(r => r.GetComponentsInChildren<TileCreator>(true))) tiles.enabled = false;
            foreach (CombatWave wave in roots.SelectMany(r => r.GetComponentsInChildren<CombatWave>(true))) wave.enabled = false;
            PlayerHealth player = roots.Select(r => r.GetComponentInChildren<PlayerHealth>(true)).FirstOrDefault(h => h)
                ?? throw new InvalidOperationException("LabBoss: no PlayerHealth found");

            GameObject runnerGo = roots.FirstOrDefault(r => r.name == "LabBossRunner");
            if (!runnerGo)
            {
                runnerGo = new GameObject("LabBossRunner");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(runnerGo, scene);
            }
            Set(Get<LabBossRunner>(runnerGo), ("player", player),
                ("warden", Asset<GameObject>(WardenPath).GetComponent<BossController>()));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
        if (labOpen && !Application.isBatchMode) EditorSceneManager.RestoreSceneManagerSetup(previous);
    }
}
