using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// B can publish one block at a time. Never replace a playable reference with an empty slot.
public static class OrbitalEncounterLinks
{
    const string Command = "Tools/Brecha/Link available orbital encounters";
    const string GameScene = "Assets/Scenes/SampleScene.unity";
    const string Folder = "Assets/OrbitalEncounters/Blocks";

    [MenuItem(Command, true)]
    static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == GameScene;

    [MenuItem(Command)]
    static void Link()
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            var route = root.GetComponentInChildren<TileCreator>(true);
            if (!route) continue;
            var missing = new List<string>();
            int changed = Bind(route, missing);
            if (changed > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Encuentros actualizados: {changed}. Pendientes: {string.Join(", ", missing)}. " +
                (changed > 0 ? "Revisa la ruta y guarda SampleScene." : "Se conserva la ruta actual."), route);
            return;
        }
        Debug.LogError("No se encontró TileCreator en la escena principal.");
    }

    public static int Bind(TileCreator route, List<string> missing)
    {
        var so = new SerializedObject(route);
        var slots = so.FindProperty("blocks");
        int changed = 0;
        for (int i = 2; i < slots.arraySize; i++)
        {
            string key = $"B{i+1:D2}";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{key}.prefab");
            if (!asset || !asset.TryGetComponent<LevelBlock>(out var block) || !asset.activeSelf)
            {
                missing.Add(key);
                if (asset) Debug.LogWarning($"Revisar la raíz de {key}. Debe estar activa y tener LevelBlock.", asset);
                continue;
            }
            var slot = slots.GetArrayElementAtIndex(i);
            var encounter = slot.FindPropertyRelative("block");
            var mirror = slot.FindPropertyRelative("mirror");
            if (encounter.objectReferenceValue == block && !mirror.boolValue) continue;
            encounter.objectReferenceValue = block;
            mirror.boolValue = false;
            changed++;
        }
        if (changed > 0) so.ApplyModifiedProperties();
        return changed;
    }
}
