using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Shared plumbing for the phase builders: prefabs are rebuilt through the Editor API (no hand-edited YAML),
// reusing existing children by name so file ids, and the scene references to them, stay stable.
internal static class BuilderKit
{
    public const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    public const string TargetBreakPath = "Assets/Prefabs/Combat/TargetBreak.prefab";
    public const string PulseHitPath = "Assets/Prefabs/Combat/PulseHit.prefab";
    public const string EncounterModels = "Assets/OrbitalEncounters/Models/"; // ArtSource/Encounters/encounters.py
    public const string OrbitalModels = "Assets/OrbitalPreview/Models/";      // A's set, ArtSource/Orbital/dock.py
    public const string HullMaterialPath = "Assets/OrbitalWorld/Alloy.mat";   // A's vertex colour hull
    public const string SparkMaterialPath = "Assets/Materials/IonSpark.mat";

    // Body of a batch-mode entry point: build, then quit with 0, or log and quit with 1.
    public static void RunBatch(Action build)
    {
        try
        {
            build();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    // Moved only by scripts: kinematic, no gravity.
    public static Rigidbody KinematicBody(GameObject go)
    {
        var body = Get<Rigidbody>(go);
        body.isKinematic = true;
        body.useGravity = false;
        return body;
    }

    // A source that only plays one-shots from code.
    public static AudioSource Voice(GameObject go, float spatialBlend, float volume)
    {
        var voice = Get<AudioSource>(go);
        voice.playOnAwake = false;
        voice.spatialBlend = spatialBlend;
        voice.volume = volume;
        return voice;
    }

    // Children created or reused by the current build; anything else is stale and removed.
    static readonly HashSet<Transform> touched = new HashSet<Transform>();

    // Opens the existing prefab or starts a new one, lets build() fill it, and saves. A rebuild with the
    // same values writes identical files.
    public static GameObject Save(string path, Action<GameObject> build)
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

    // Marks an object (and so its subtree root) as part of the current build.
    public static void Keep(Transform t) => touched.Add(t);

    // Keeps a whole subtree (a nested prefab instance must never lose its own children).
    public static void KeepTree(Transform t)
    {
        foreach (Transform node in t.GetComponentsInChildren<Transform>(true)) touched.Add(node);
    }

    // Nested prefab instance reused by name, so a rebuild keeps its file ids.
    public static GameObject Instance(GameObject prefab, string name, Transform parent, Vector3 position, Vector3 euler, Vector3 scale)
    {
        Transform existing = parent.Find(name);
        GameObject go = existing && PrefabUtility.GetCorrespondingObjectFromSource(existing.gameObject) == prefab
            ? existing.gameObject : null;
        if (!go)
        {
            if (existing) Object.DestroyImmediate(existing.gameObject);
            go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
        }
        go.transform.localPosition = position;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        KeepTree(go.transform);
        return go;
    }

    // Unity objects override ==, so no ?? here: a missing component is a "fake null".
    public static T Get<T>(GameObject go) where T : Component
    {
        T found = go.GetComponent<T>();
        return found ? found : go.AddComponent<T>();
    }

    public static void Set(Object target, params (string name, object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach (var (name, value) in values)
        {
            SerializedProperty p = so.FindProperty(name) ?? throw new ArgumentException($"{target.GetType().Name}.{name} not found");
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case null: p.objectReferenceValue = null; break;
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case Vector3 v3: p.vector3Value = v3; break;
                case Color c: p.colorValue = c; break;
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

    public static GameObject Node(string name, Transform parent, Vector3 position, int layer)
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

    // Visual-only primitive: its auto collider is removed, gameplay volumes are added explicitly.
    public static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
        Vector3 euler, Material material, int layer)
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

    // Visual-only mesh from an orbital FBX (vertex colour hull). The importer reverses the authored forward axis,
    // so every model gets half a turn on top of its own rotation. A negative x scale mirrors it.
    public static Renderer Model(string fbxPath, string name, Transform parent, Vector3 position, Vector3 euler,
        Vector3 scale, Material material, int layer)
    {
        GameObject go = Node(name, parent, position, layer);
        go.transform.localRotation = Quaternion.Euler(euler) * Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = scale;
        Get<MeshFilter>(go).sharedMesh = Asset<GameObject>(fbxPath).GetComponentInChildren<MeshFilter>().sharedMesh;
        var renderer = Get<MeshRenderer>(go);
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    public static Material Material(string folder, string name, Color baseColor, float metallic, float smoothness, Color emission)
    {
        string path = $"{folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", baseColor);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        // Emission stays enabled (black when idle) so flashes and warnings can drive it.
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", emission);
        // URP's material validation (run by the editor on import) derives _EMISSION from this flag:
        // with None it switched emission off in every editor session (hit flashes, eyes and glows vanished).
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

    public static T Asset<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        return asset ? asset : throw new FileNotFoundException(path);
    }
}
