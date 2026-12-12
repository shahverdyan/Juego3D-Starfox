using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Builds the phase 2B enemy prefabs from primitives and the LabB test scene, through the Editor API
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
    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    const string DeathEffectPath = "Assets/Prefabs/Combat/TargetBreak.prefab";
    const string ShotImpactPath = "Assets/Prefabs/Combat/PulseHit.prefab";
    const string RockPath = "Assets/Prefabs/asteroid6.prefab";
    const int EnemyLayer = 8, EnemyShotLayer = 9;

    struct Palette { public Material graphite, ivory, threat, shot; }

    [MenuItem("Tools/Brecha/Build Phase-2B Prefabs")]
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
        string[] prefabs = { ScoutPath, ChargerPath, SentryPath, ShotPath };
        if (askBeforeOverwrite && prefabs.Any(File.Exists) && !EditorUtility.DisplayDialog("Brecha · Fase 2B",
                "Se reconstruirán Scout, Charger, Sentry y EnemyShot (se perderán los ajustes manuales de esos prefabs) " +
                "y LabB se volverá a copiar desde SampleScene. SampleScene no se modifica.", "Reconstruir", "Cancelar"))
            return;
        if (askBeforeOverwrite && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(PrefabFolder);
        Directory.CreateDirectory(MaterialFolder);
        ToneSynth.Generate(); // deterministic: same bytes every run, always in sync with the code
        AssetDatabase.Refresh();

        Palette palette = BuildMaterials();
        EnemyShot shot = Save(ShotPath, root => BuildShot(root, palette)).GetComponent<EnemyShot>();
        GameObject scout = Save(ScoutPath, root => BuildScout(root, palette, shot));
        GameObject charger = Save(ChargerPath, root => BuildCharger(root, palette));
        GameObject sentry = Save(SentryPath, root => BuildSentry(root, palette, shot));
        BuildLabB(scout, charger, sentry);
        AssetDatabase.SaveAssets();
    }

    // ---------- Prefab plumbing ----------

    // Children created or reused by the current build; anything else is stale and removed.
    static readonly System.Collections.Generic.HashSet<Transform> touched = new System.Collections.Generic.HashSet<Transform>();

    // Opens the existing prefab or starts a new one, lets build() fill it, and saves. Existing objects are
    // reused by name, so file ids (and scene references to the prefab) stay stable and a rebuild with the
    // same values writes identical files.
    static GameObject Save(string path, Action<GameObject> build)
    {
        bool exists = File.Exists(path);
        GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(Path.GetFileNameWithoutExtension(path));
        try
        {
            touched.Clear();
            build(root);
            RemoveStale(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            if (exists) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // Unity objects override ==, so no ?? here: a missing component is a "fake null".
    static T Get<T>(GameObject go) where T : Component
    {
        T found = go.GetComponent<T>();
        return found ? found : go.AddComponent<T>();
    }

    static void Set(Object target, params (string name, object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach (var (name, value) in values)
        {
            SerializedProperty p = so.FindProperty(name) ?? throw new ArgumentException($"{target.GetType().Name}.{name} not found");
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case null: p.objectReferenceValue = null; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case Enum e: p.enumValueIndex = Convert.ToInt32(e); break;
                case Object[] array:
                    p.arraySize = array.Length;
                    for (int k = 0; k < array.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = array[k];
                    break;
                default: throw new ArgumentException($"Unsupported value for {name}");
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void RemoveStale(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (touched.Contains(child)) RemoveStale(child);
            else Object.DestroyImmediate(child.gameObject);
        }
    }

    static GameObject Node(string name, Transform parent, Vector3 position, int layer)
    {
        Transform existing = parent.Find(name);
        GameObject go = existing ? existing.gameObject : new GameObject(name);
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        touched.Add(go.transform);
        return go;
    }

    // Visual-only primitive: its auto collider is removed, gameplay volumes live on the root.
    static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
        Vector3 euler, Material material, int layer = EnemyLayer)
    {
        Transform existing = parent.Find(name);
        GameObject go = existing ? existing.gameObject : GameObject.CreatePrimitive(type);
        go.name = name;
        go.layer = layer;
        foreach (Collider c in go.GetComponents<Collider>()) Object.DestroyImmediate(c);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        touched.Add(go.transform);
        return renderer;
    }

    // ---------- Materials ----------

    static Palette BuildMaterials() => new Palette
    {
        graphite = Material("EnemyGraphite", Hex("#2B2F36"), 0.6f, 0.55f, Color.black),
        ivory = Material("EnemyIvory", Hex("#E8E2D0"), 0.1f, 0.4f, Color.black),
        threat = Material("EnemyThreat", Hex("#FF6A1A"), 0f, 0.5f, Hex("#FF6A1A") * 3f),
        shot = Material("EnemyShotGlow", Hex("#FF6A1A"), 0f, 0.5f, Hex("#FF6A1A") * 4f),
    };

    static Material Material(string name, Color baseColor, float metallic, float smoothness, Color emission)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", baseColor);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        // Emission stays enabled (black when idle) so hit flashes and warnings can drive it.
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", emission);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

    // ---------- Shared enemy setup ----------

    static T Asset<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        return asset ? asset : throw new FileNotFoundException(path);
    }

    static void SetupEnemy(GameObject root, int health, EnemyBehaviour.Mode mode, int contactDamage,
        Renderer eye, Renderer[] flashParts, Transform visual, Transform[] muzzles, EnemyShot shot, Transform head = null,
        string warnClipPath = ToneSynth.WarnPath)
    {
        root.layer = EnemyLayer;
        root.transform.localRotation = Quaternion.identity;

        var body = Get<Rigidbody>(root);
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        var voice = Get<AudioSource>(root);
        voice.playOnAwake = false;
        voice.spatialBlend = 0.6f;
        voice.volume = 0.8f;

        Set(Get<EnemyHealth>(root), ("maxHealth", health),
            ("destructionEffect", Asset<GameObject>(DeathEffectPath).GetComponent<ParticleSystem>()));

        var telegraph = Get<EnemyTelegraph>(root);
        Set(telegraph, ("eyes", new Object[] { eye }), ("voice", voice),
            ("warnClip", Asset<AudioClip>(warnClipPath)));

        Set(Get<EnemyHitReaction>(root), ("flashRenderers", flashParts.Cast<Object>().ToArray()), ("visual", visual));

        Set(Get<EnemyBehaviour>(root), ("mode", mode), ("telegraph", telegraph),
            ("muzzles", muzzles.Cast<Object>().ToArray()), ("shotPrefab", shot),
            ("shotClip", Asset<AudioClip>(ToneSynth.ShotPath)), ("contactDamage", contactDamage), ("head", head));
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
        root.transform.localScale = Vector3.one * 0.35f;
        foreach (Collider c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
        if (!root.GetComponent<MeshFilter>())
            root.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
        Get<MeshRenderer>(root).sharedMaterial = palette.shot;

        var trail = Get<TrailRenderer>(root);
        trail.time = 0.12f;
        trail.widthMultiplier = 0.3f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.sharedMaterial = palette.shot;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Set(Get<EnemyShot>(root),
            ("impactEffect", Asset<GameObject>(ShotImpactPath).GetComponent<ParticleSystem>()),
            ("impactSound", Asset<AudioClip>(ToneSynth.ShotHitPath)));
    }

    static void BuildScout(GameObject root, Palette p, EnemyShot shot)
    {
        Transform visual = Node("Visual", root.transform, Vector3.zero, EnemyLayer).transform;
        Renderer hull = Part(PrimitiveType.Cube, "Wedge", visual, Vector3.zero, new Vector3(0.35f, 0.18f, 1.3f), Vector3.zero, p.graphite);
        Renderer finL = Part(PrimitiveType.Cube, "FinL", visual, new Vector3(-0.45f, 0.05f, 0.15f), new Vector3(0.7f, 0.04f, 0.5f), new Vector3(0, 0, -25f), p.ivory);
        Renderer finR = Part(PrimitiveType.Cube, "FinR", visual, new Vector3(0.45f, 0.05f, 0.15f), new Vector3(0.7f, 0.04f, 0.5f), new Vector3(0, 0, 25f), p.ivory);
        Renderer eye = Part(PrimitiveType.Sphere, "Eye", visual, new Vector3(0f, 0.11f, -0.2f), Vector3.one * 0.18f, Vector3.zero, p.threat);
        Transform muzzle = Node("Muzzle", root.transform, new Vector3(0f, 0f, -0.75f), EnemyLayer).transform;

        OnlyCollider<BoxCollider>(root);
        var box = Get<BoxCollider>(root);
        box.isTrigger = true;
        box.center = Vector3.zero;
        box.size = new Vector3(1.4f, 0.4f, 1.3f);

        SetupEnemy(root, 20, EnemyBehaviour.Mode.Scout, 15, eye, new[] { hull, finL, finR }, visual, new[] { muzzle }, shot);
    }

    static void BuildCharger(GameObject root, Palette p)
    {
        Transform visual = Node("Visual", root.transform, Vector3.zero, EnemyLayer).transform;
        Renderer hull = Part(PrimitiveType.Capsule, "Hull", visual, Vector3.zero, new Vector3(0.9f, 0.8f, 0.9f), new Vector3(90f, 0, 0), p.graphite);
        // Pincer tips lean inwards.
        Renderer pincerL = Part(PrimitiveType.Cube, "PincerL", visual, new Vector3(-0.35f, 0f, -0.9f), new Vector3(0.12f, 0.12f, 0.8f), new Vector3(0, -15f, 0), p.ivory);
        Renderer pincerR = Part(PrimitiveType.Cube, "PincerR", visual, new Vector3(0.35f, 0f, -0.9f), new Vector3(0.12f, 0.12f, 0.8f), new Vector3(0, 15f, 0), p.ivory);
        Renderer eye = Part(PrimitiveType.Sphere, "Eye", visual, new Vector3(0f, 0.18f, -0.62f), Vector3.one * 0.3f, Vector3.zero, p.threat);

        OnlyCollider<CapsuleCollider>(root);
        var capsule = Get<CapsuleCollider>(root);
        capsule.isTrigger = true;
        capsule.direction = 2;
        capsule.radius = 0.45f;
        capsule.height = 2.4f;
        capsule.center = new Vector3(0f, 0f, -0.3f);

        SetupEnemy(root, 40, EnemyBehaviour.Mode.Charger, 25, eye, new[] { hull, pincerL, pincerR }, visual, new Transform[0], null,
            warnClipPath: ToneSynth.ChargerWarnPath);
    }

    static void BuildSentry(GameObject root, Palette p, EnemyShot shot)
    {
        Transform visual = Node("Visual", root.transform, Vector3.zero, EnemyLayer).transform;

        // Decorative rock base reusing the existing asteroid mesh, scaled to ~1.6 u.
        var source = Asset<GameObject>(RockPath);
        var rock = Node("Rock", visual, new Vector3(0f, -0.95f, 0f), EnemyLayer);
        Mesh mesh = source.GetComponentInChildren<MeshFilter>().sharedMesh;
        Get<MeshFilter>(rock).sharedMesh = mesh;
        Get<MeshRenderer>(rock).sharedMaterials = source.GetComponentInChildren<MeshRenderer>().sharedMaterials;
        float size = Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.y, mesh.bounds.size.z);
        rock.transform.localScale = Vector3.one * (size > 0f ? 1.6f / size : 1f);

        Renderer pedestal = Part(PrimitiveType.Cylinder, "Pedestal", visual, new Vector3(0f, -0.35f, 0f), new Vector3(0.5f, 0.35f, 0.5f), Vector3.zero, p.graphite);
        Transform head = Node("Head", visual, new Vector3(0f, 0.2f, 0f), EnemyLayer).transform;
        Renderer block = Part(PrimitiveType.Cube, "HeadBlock", head, Vector3.zero, new Vector3(0.8f, 0.5f, 0.7f), Vector3.zero, p.ivory);
        Renderer barrelL = Part(PrimitiveType.Cube, "BarrelL", head, new Vector3(-0.18f, 0f, -0.6f), new Vector3(0.12f, 0.12f, 0.9f), Vector3.zero, p.graphite);
        Renderer barrelR = Part(PrimitiveType.Cube, "BarrelR", head, new Vector3(0.18f, 0f, -0.6f), new Vector3(0.12f, 0.12f, 0.9f), Vector3.zero, p.graphite);
        Renderer eye = Part(PrimitiveType.Sphere, "Eye", head, new Vector3(0f, 0.15f, -0.36f), Vector3.one * 0.2f, Vector3.zero, p.threat);
        Transform muzzleL = Node("MuzzleL", head, new Vector3(-0.18f, 0f, -1.08f), EnemyLayer).transform;
        Transform muzzleR = Node("MuzzleR", head, new Vector3(0.18f, 0f, -1.08f), EnemyLayer).transform;

        OnlyCollider<BoxCollider>(root);
        var box = Get<BoxCollider>(root);
        box.isTrigger = true;
        // Covers the rock base (down to y -1.77), the head and the barrel tips.
        box.center = new Vector3(0f, -0.65f, -0.3f);
        box.size = new Vector3(1.2f, 2.5f, 1.7f);

        SetupEnemy(root, 50, EnemyBehaviour.Mode.Sentry, 20, eye, new[] { pedestal, block, barrelL, barrelR }, visual,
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

        // A plain file copy keeps LabB's own GUID between rebuilds; SampleScene is only read.
        File.Copy(SampleScenePath, LabBPath, true);
        AssetDatabase.ImportAsset(LabBPath, ImportAssetOptions.ForceUpdate);

        PointWaveAtEnemies(LabBPath, scout, charger, sentry);

        if (labOpen && !Application.isBatchMode) EditorSceneManager.RestoreSceneManagerSetup(previous);
    }

    // ---------- SampleScene (integration, agreed with A) ----------

    // One-shot: points SampleScene's test wave at the three enemies, same layout as LabB.
    [MenuItem("Tools/Brecha/Connect Enemies In SampleScene")]
    public static void ConnectSampleScene()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        bool sampleOpen = previous.Any(s => s.path == SampleScenePath);
        if (sampleOpen) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        PointWaveAtEnemies(SampleScenePath, Asset<GameObject>(ScoutPath), Asset<GameObject>(ChargerPath), Asset<GameObject>(SentryPath));

        if (sampleOpen && !Application.isBatchMode) EditorSceneManager.RestoreSceneManagerSetup(previous);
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
