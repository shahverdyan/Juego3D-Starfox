using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using static BuilderKit;

// Builds the phase 2B enemy prefabs from the orbital meshes and the LabB test scene, through the Editor API
// (no hand-edited YAML). Re-running keeps each prefab's root components, so scene references survive.
public static class Phase2BBuilder
{
    public const string PrefabFolder = "Assets/Prefabs/Enemies";
    public const string MaterialFolder = "Assets/Materials/Enemies";
    public const string ScoutPath = PrefabFolder + "/Scout.prefab";
    public const string ChargerPath = PrefabFolder + "/Charger.prefab";
    public const string SentryPath = PrefabFolder + "/Sentry.prefab";
    public const string ShotPath = PrefabFolder + "/EnemyShot.prefab";
    public const string LabBPath = "Assets/Scenes/LabB.unity";
    const int EnemyLayer = Layers.Enemy, EnemyShotLayer = Layers.EnemyShot;

    struct Palette { public Material hull, threat, shot; }

    [MenuItem("Tools/Brecha/Build Phase-2B Prefabs")]
    static void BuildFromMenu() => BuildAll(true);

    public static void BuildAllBatch() => RunBatch(() => BuildAll(false));

    public static void BuildAll(bool askBeforeOverwrite)
    {
        string[] prefabs = { ScoutPath, ChargerPath, SentryPath, ShotPath };
        if (askBeforeOverwrite && prefabs.Any(File.Exists) && !EditorUtility.DisplayDialog("Brecha · Fase 2B",
                "Se reconstruirán Scout, Charger, Sentry y EnemyShot (se perderán los ajustes manuales de esos prefabs) " +
                "y LabB se volverá a copiar desde SampleScene. SampleScene no se modifica.", "Reconstruir", "Cancelar"))
            return;
        if (askBeforeOverwrite && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(PrefabFolder);
        Directory.CreateDirectory(MaterialFolder);
        ToneSynth.Generate(); // deterministic: same bytes every run, always in sync with the code
        LevelSounds.WriteAll(LevelSounds.Folder);
        AssetDatabase.Refresh();

        // Shared effect first: BuilderKit.Save never nests.
        FeedbackAssets.HazardSpark();

        Palette palette = BuildMaterials();
        EnemyShot shot = Save(ShotPath, root => BuildShot(root, palette)).GetComponent<EnemyShot>();
        GameObject scout = Save(ScoutPath, root => BuildScout(root, palette, shot));
        GameObject charger = Save(ChargerPath, root => BuildCharger(root, palette));
        GameObject sentry = Save(SentryPath, root => BuildSentry(root, palette, shot));
        BuildLabB(scout, charger, sentry);
        AssetDatabase.SaveAssets();
    }

    // ---------- Prefab plumbing (BuilderKit) ----------

    static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
        Vector3 euler, Material material, int layer = EnemyLayer) =>
        BuilderKit.Part(type, name, parent, position, scale, euler, material, layer);

    // ---------- Materials ----------

    static Palette BuildMaterials()
    {
        // Ivory still dresses the boss's rim, which fury repaints.
        Material("EnemyIvory", Hex("#E8E2D0"), 0.1f, 0.4f, Color.black);
        return new Palette
        {
            hull = Asset<Material>(HullMaterialPath),
            threat = Material("EnemyThreat", Hex("#FF6A1A"), 0f, 0.5f, Hex("#FF6A1A") * 3f),
            // Red, and given as a linear colour: the scenery owns amber and white, and a washed-out shot reads as a lamp.
            shot = Material("EnemyShotGlow", Color.black, 0f, 0f, Hex("#FF1428").linear * 2.2f),
        };
    }

    static Material Material(string name, Color baseColor, float metallic, float smoothness, Color emission) =>
        BuilderKit.Material(MaterialFolder, name, baseColor, metallic, smoothness, emission);

    // ---------- Shared enemy setup ----------

    static void SetupEnemy(GameObject root, int health, EnemyBehaviour.Mode mode, int contactDamage,
        Renderer eye, Renderer[] flashParts, Transform visual, Transform[] muzzles, EnemyShot shot, Transform head = null,
        string warnClipPath = ToneSynth.WarnPath)
    {
        root.layer = EnemyLayer;
        root.transform.localRotation = Quaternion.identity;

        var body = KinematicBody(root);
        body.interpolation = RigidbodyInterpolation.Interpolate;

        var voice = Voice(root, 0.6f, 0.8f);

        Set(Get<EnemyHealth>(root), ("maxHealth", health),
            ("destructionEffect", Asset<GameObject>(TargetBreakPath).GetComponent<ParticleSystem>()));

        // Hit answer: A's PulseHit spark and sound (PlayerWeapons leaves them to an enemy's own ImpactFeedback),
        // plus a metallic tick played detached from the enemy: its root source also carries the warning and the
        // shots (a pitch change would bend them) and dies with the enemy (it would cut the killing blow's tick).
        Set(Get<ImpactFeedback>(root), ("effect", Asset<GameObject>(PulseHitPath).GetComponent<ParticleSystem>()), ("voice", null),
            ("clip", Asset<AudioClip>(ToneSynth.EnemyHitPath)), ("volume", 0.5f));
        // Contact answer: spark and thud at the contact point, on its own child so it never answers hits.
        var contact = Get<ImpactFeedback>(Node("ContactFeedback", root.transform, Vector3.zero, EnemyLayer));
        Set(contact, ("effect", Asset<GameObject>(FeedbackAssets.HazardSparkPath).GetComponent<ParticleSystem>()), ("voice", null),
            ("clip", Asset<AudioClip>(LevelSounds.HazardHitPath)), ("volume", 0.7f));

        var telegraph = Get<EnemyTelegraph>(root);
        Set(telegraph, ("eyes", new Object[] { eye }), ("voice", voice),
            ("warnClip", Asset<AudioClip>(warnClipPath)));

        Set(Get<EnemyHitReaction>(root), ("flashRenderers", flashParts.Cast<Object>().ToArray()), ("visual", visual));

        Set(Get<EnemyBehaviour>(root), ("mode", mode), ("telegraph", telegraph),
            ("muzzles", muzzles.Cast<Object>().ToArray()), ("shotPrefab", shot),
            ("shotClip", Asset<AudioClip>(ToneSynth.ShotPath)), ("contactDamage", contactDamage), ("head", head),
            ("contactFeedback", contact));
    }

    static void OnlyCollider<T>(GameObject root) where T : Collider
    {
        foreach (Collider c in root.GetComponents<Collider>())
            if (!(c is T)) Object.DestroyImmediate(c);
    }

    // ---------- Prefabs (all face -Z, towards the incoming ship) ----------

    static void BuildShot(GameObject root, Palette palette)
    {
        root.layer = EnemyShotLayer;
        root.transform.localScale = Vector3.one * 0.45f; // still inside the 0.25 radius that hurts
        foreach (Collider c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
        if (!root.GetComponent<MeshFilter>())
            root.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
        Get<MeshRenderer>(root).sharedMaterial = palette.shot;

        var trail = Get<TrailRenderer>(root);
        trail.time = 0.18f;
        trail.widthMultiplier = 0.38f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.sharedMaterial = palette.shot;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Set(Get<EnemyShot>(root),
            ("impactEffect", Asset<GameObject>(PulseHitPath).GetComponent<ParticleSystem>()),
            ("impactSound", Asset<AudioClip>(ToneSynth.ShotHitPath)));
    }

    static void BuildScout(GameObject root, Palette p, EnemyShot shot)
    {
        Transform visual = Node("Visual", root.transform, Vector3.zero, EnemyLayer).transform;
        Renderer hull = Model(OrbitalModels + "Manta.fbx", "Manta", visual, Vector3.zero, Vector3.zero, Vector3.one, p.hull, EnemyLayer);
        Renderer trim = Model(EncounterModels + "ScoutTrim.fbx", "Trim", visual, Vector3.zero, Vector3.zero, Vector3.one, p.hull, EnemyLayer);
        Renderer eye = Part(PrimitiveType.Sphere, "Eye", visual, new Vector3(0f, 0f, -0.644f), new Vector3(0.21f, 0.19f, 0.095f), Vector3.zero, p.threat);
        Transform muzzle = Node("Muzzle", root.transform, new Vector3(0f, 0f, -0.75f), EnemyLayer).transform;

        OnlyCollider<BoxCollider>(root);
        var box = Get<BoxCollider>(root);
        box.isTrigger = true;
        box.center = Vector3.zero;
        box.size = new Vector3(1.4f, 0.4f, 1.3f);

        SetupEnemy(root, 50, EnemyBehaviour.Mode.Scout, 15, eye, new[] { hull, trim }, visual, new[] { muzzle }, shot);
        Set(root.GetComponent<EnemyBehaviour>(), ("crossWidth", EnemyBehaviour.DefaultCrossWidth));
    }

    static void BuildCharger(GameObject root, Palette p)
    {
        Transform visual = Node("Visual", root.transform, Vector3.zero, EnemyLayer).transform;
        Renderer hull = Model(EncounterModels + "ChargerHull.fbx", "Hull", visual, Vector3.zero, Vector3.zero, Vector3.one, p.hull, EnemyLayer);
        Renderer pincerL = Model(EncounterModels + "ChargerPincer.fbx", "PincerL", visual, new Vector3(-0.35f, 0f, -0.9f), Vector3.zero, new Vector3(-1f, 1f, 1f), p.hull, EnemyLayer);
        Renderer pincerR = Model(EncounterModels + "ChargerPincer.fbx", "PincerR", visual, new Vector3(0.35f, 0f, -0.9f), Vector3.zero, Vector3.one, p.hull, EnemyLayer);
        Renderer eye = Part(PrimitiveType.Sphere, "Eye", visual, new Vector3(0f, 0.18f, -0.62f), Vector3.one * 0.3f, Vector3.zero, p.threat);

        OnlyCollider<CapsuleCollider>(root);
        var capsule = Get<CapsuleCollider>(root);
        capsule.isTrigger = true;
        capsule.direction = 2;
        capsule.radius = 0.45f;
        capsule.height = 2.4f;
        capsule.center = new Vector3(0f, 0f, -0.3f);

        SetupEnemy(root, 100, EnemyBehaviour.Mode.Charger, 25, eye, new[] { hull, pincerL, pincerR }, visual, new Transform[0], null,
            warnClipPath: ToneSynth.ChargerWarnPath);
    }

    static void BuildSentry(GameObject root, Palette p, EnemyShot shot)
    {
        Transform visual = Node("Visual", root.transform, Vector3.zero, EnemyLayer).transform;

        Renderer pedestal = Model(EncounterModels + "SentryBase.fbx", "Base", visual, Vector3.zero, Vector3.zero, Vector3.one, p.hull, EnemyLayer);
        Transform head = Node("Head", visual, new Vector3(0f, 0.2f, 0f), EnemyLayer).transform;
        Renderer turret = Model(EncounterModels + "SentryHead.fbx", "HeadModel", head, Vector3.zero, Vector3.zero, Vector3.one, p.hull, EnemyLayer);
        Renderer eye = Part(PrimitiveType.Sphere, "Eye", head, new Vector3(0f, 0.15f, -0.36f), Vector3.one * 0.2f, Vector3.zero, p.threat);
        Transform muzzleL = Node("MuzzleL", head, new Vector3(-0.18f, 0f, -1.08f), EnemyLayer).transform;
        Transform muzzleR = Node("MuzzleR", head, new Vector3(0.18f, 0f, -1.08f), EnemyLayer).transform;

        OnlyCollider<BoxCollider>(root);
        var box = Get<BoxCollider>(root);
        box.isTrigger = true;
        // Covers the pedestal (down to y -1.82), the head and the barrel tips.
        box.center = new Vector3(0f, -0.65f, -0.3f);
        box.size = new Vector3(1.2f, 2.5f, 1.7f);

        SetupEnemy(root, 125, EnemyBehaviour.Mode.Sentry, 20, eye, new[] { pedestal, turret }, visual,
            new[] { muzzleL, muzzleR }, shot, head);
        // Short first delay: a Sentry spawned 19 u ahead must still have room for a dodgeable burst.
        Set(root.GetComponent<EnemyBehaviour>(), ("firstDelay", 0.15f));
    }

    // ---------- LabB ----------

    static void BuildLabB(GameObject scout, GameObject charger, GameObject sentry)
    {
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        bool labOpen = previous.Any(s => s.path == LabBPath);
        if (labOpen) EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

        // Copied once, like LabBlocks and LabBoss: a rebuild never overwrites the lab with today's game scene.
        // SampleScene is only read.
        if (!File.Exists(LabBPath))
        {
            File.Copy(SampleScenePath, LabBPath);
            AssetDatabase.ImportAsset(LabBPath, ImportAssetOptions.ForceUpdate);
        }

        PointWaveAtEnemies(LabBPath, scout, charger, sentry);

        if (labOpen && !Application.isBatchMode) EditorSceneManager.RestoreSceneManagerSetup(previous);
    }

    static void PointWaveAtEnemies(string scenePath, GameObject scout, GameObject charger, GameObject sentry)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            CombatWave wave = scene.GetRootGameObjects()
                .Select(r => r.GetComponentInChildren<CombatWave>(true)).FirstOrDefault(w => w)
                ?? throw new InvalidOperationException($"{scenePath}: no CombatWave found");

            var so = new SerializedObject(wave);
            SerializedProperty formation = so.FindProperty("formation");
            (GameObject prefab, Vector2 position)[] slots =
            {
                (scout, new Vector2(-2.5f, 1.2f)),
                (charger, new Vector2(0f, 0f)),
                (sentry, new Vector2(2.5f, -1.5f)),
            };
            formation.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                SerializedProperty slot = formation.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("prefab").objectReferenceValue = slots[i].prefab.GetComponent<EnemyHealth>();
                slot.FindPropertyRelative("position").vector2Value = slots[i].position;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
