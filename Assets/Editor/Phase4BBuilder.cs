using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using static BuilderKit;

// Builds the phase 4B boss from the orbital meshes through the Editor API (no hand-edited YAML): the Warden prefab,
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

    const string IvoryPath = "Assets/Materials/Enemies/EnemyIvory.mat";
    const string StripePath = "Assets/Materials/Level/StripeYellow.mat";
    const int EnemyLayer = Layers.Enemy, CrownBeams = 8;
    const float CrownRadius = 3.2f;
    static readonly Color CoreGlow = Hex("#FF5214").linear * 2.4f; // linear, or it washes out to pale yellow

    struct Palette { public Material hull, ivory, stripe, core, tip; }

    [MenuItem("Tools/Brecha/Build Phase-4B")]
    static void BuildFromMenu() => BuildAll(true);

    public static void BuildAllBatch() => RunBatch(() => BuildAll(false));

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
        BlastBuilder.BuildAll(p.core);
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
        hull = Asset<Material>(HullMaterialPath),
        ivory = Asset<Material>(IvoryPath),
        stripe = Asset<Material>(StripePath),
        core = Material(MaterialFolder, "BossCore", Hex("#FF5214"), 0f, 0.6f, CoreGlow),
        // EnemyTelegraph drives the tips' emission at runtime; this is only the editor look.
        tip = Material(MaterialFolder, "BossCrownTip", Hex("#FF7A1A"), 0f, 0.5f, Hex("#FF7A1A") * 0.8f),
    };

    static ParticleSystem BuildSpark(string path, string hex)
    {
        if (!File.Exists(path)) AssetDatabase.CopyAsset(PulseHitPath, path);
        return Save(path, root =>
        {
            var main = root.GetComponent<ParticleSystem>().main;
            main.startColor = Hex(hex);
        }).GetComponent<ParticleSystem>();
    }

    // Each damageable part has its own source: per-hit pitch changes never bend the boss's other sounds.
    static AudioSource Voice(GameObject go, float volume) => BuilderKit.Voice(go, 0.3f, volume);

    // ---------- Warden ----------

    static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
        Vector3 euler, Material material) =>
        BuilderKit.Part(type, name, parent, position, scale, euler, material, EnemyLayer);

    static Renderer Model(string file, string name, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, Material material) =>
        BuilderKit.Model(EncounterModels + file + ".fbx", name, parent, position, euler, scale, material, EnemyLayer);

    static void BuildWarden(GameObject root, Palette p, ParticleSystem plateSpark, ParticleSystem coreSpark, ParticleSystem muzzleFlash)
    {
        root.layer = EnemyLayer;
        foreach (Collider c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
        KinematicBody(root);
        AudioSource voice = Voice(root, 1f);

        Transform visual = Node("Visual", root.transform, Vector3.zero, EnemyLayer).transform;
        Transform crown = Node("Crown", visual, new Vector3(0f, 0f, 0.6f), EnemyLayer).transform;
        var tips = new Renderer[CrownBeams];
        var trim = new Object[CrownBeams + 1];
        var arms = new Object[CrownBeams];
        for (int i = 0; i < CrownBeams; i++)
        {
            float angle = i * 360f / CrownBeams;
            Vector3 radial = Quaternion.Euler(0f, 0f, angle) * Vector3.up;
            Vector3 euler = new Vector3(0f, 0f, angle);
            // One node per arm: the meltdown tears them off whole.
            Transform arm = Node($"Arm{i}", crown, radial * CrownRadius, EnemyLayer).transform;
            arms[i] = arm;
            Model("WardenBeam", $"Beam{i}", arm, Vector3.zero, euler, Vector3.one, p.hull);
            trim[i] = Model("WardenStripe", $"Stripe{i}", arm, radial * 0.3f, euler, Vector3.one, p.stripe);
            tips[i] = Part(PrimitiveType.Sphere, $"Tip{i}", arm, radial * 1.45f, Vector3.one * 0.5f, Vector3.zero, p.tip);
        }
        Model("WardenShell", "Shell", visual, new Vector3(0f, 0f, 1.4f), Vector3.zero, Vector3.one, p.hull);
        trim[CrownBeams] = Model("WardenRim", "Rim", visual, new Vector3(0f, 0f, 1.55f), Vector3.zero, Vector3.one, p.ivory);

        // Core: the only damageable part, its collider is enabled only while the plates are open.
        GameObject core = Node("Core", root.transform, Vector3.zero, EnemyLayer);
        Renderer coreMesh = Model("WardenCore", "CoreMesh", core.transform, Vector3.zero, Vector3.zero, Vector3.one, p.core);
        var coreCollider = Get<SphereCollider>(core);
        coreCollider.isTrigger = true;
        coreCollider.radius = 1.1f;
        coreCollider.center = Vector3.zero;
        coreCollider.enabled = false;
        var coreHealth = Get<EnemyHealth>(core);
        Set(coreHealth, ("maxHealth", 1800), ("destructionEffect", null)); // BossController plays the meltdown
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
            ("pressureGap", 0.5f), ("furyAttacks", 2),
            ("furyRenderers", trim),
            ("crown", crown), ("visual", visual), ("telegraph", telegraph), ("muzzles", muzzles),
            ("shotPrefab", Asset<GameObject>(Phase2BBuilder.ShotPath).GetComponent<EnemyShot>()),
            ("voice", voice), ("enterClip", Asset<AudioClip>(BossSounds.EnterPath)),
            ("openClip", Asset<AudioClip>(BossSounds.OpenPath)), ("shotClip", Asset<AudioClip>(ToneSynth.ShotPath)),
            ("explodeClip", Asset<AudioClip>(BossSounds.ExplodePath)), ("furyClip", Asset<AudioClip>(BossSounds.FuryPath)),
            ("explosionEffect", Asset<GameObject>(BlastBuilder.ArmBlastPath).GetComponent<ParticleSystem>()),
            ("overloadEffect", Asset<GameObject>(BlastBuilder.OverloadPath)),
            ("finalEffect", Asset<GameObject>(BlastBuilder.MeltdownPath).GetComponent<ParticleSystem>()),
            ("explosions", CrownBeams), ("arms", arms),
            ("muzzleFlash", muzzleFlash));
    }

    // Two plates cover the core (radius 1.1) edge to edge; BossController slides them 1.6 u outwards.
    static Transform BuildPlate(Transform parent, string name, float side, Palette p, ParticleSystem spark)
    {
        GameObject plate = Node(name, parent, new Vector3(side * 0.75f, 0f, -1.3f), EnemyLayer);
        Transform mesh = Node("Mesh", plate.transform, Vector3.zero, EnemyLayer).transform;
        Model("WardenPlate", "Door", mesh, Vector3.zero, Vector3.zero, new Vector3(side, 1f, 1f), p.hull);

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
