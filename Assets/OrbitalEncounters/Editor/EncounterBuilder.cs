using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static BuilderKit;

// Builds B's orbital encounters through the Editor API: the numbered blocks that A links into the
// route, made with the hazards of Phase3BBuilder, and LabOrbital, a playable copy of the game scene that already uses them.
public static class EncounterBuilder
{
    const string Root = "Assets/OrbitalEncounters";
    public const string BlockFolder = Root + "/Blocks"; // read by OrbitalEncounterLinks
    public const string B03Path = BlockFolder + "/B03.prefab";
    public const string B07Path = BlockFolder + "/B07.prefab";
    public const string LabPath = "Assets/Scenes/LabOrbital.unity";
    public static readonly string[] GeneratedPrefabs = { B03Path, B07Path };

    [MenuItem("Tools/Brecha/Build Phase-6B Encounters")]
    static void BuildFromMenu() => BuildAll(true);

    public static void BuildAllBatch() => RunBatch(() => BuildAll(false));

    public static void BuildAll(bool askBeforeOverwrite)
    {
        if (askBeforeOverwrite && GeneratedPrefabs.Any(File.Exists) && !EditorUtility.DisplayDialog("Brecha · Fase 6B",
                "Se reconstruirán los bloques orbitales (se perderán sus ajustes manuales). " +
                "SampleScene no se modifica.", "Reconstruir", "Cancelar"))
            return;
        if (askBeforeOverwrite && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(BlockFolder);
        AssetDatabase.Refresh();

        Save(B03Path, BuildB03);
        Save(B07Path, BuildB07);
        AssetDatabase.SaveAssets();
        BuildLab();
    }

    // ---------- Blocks (local z: 0 at entry, 150 at exit) ----------

    static void BlockRoot(GameObject root)
    {
        root.layer = Layers.Default;
        Get<LevelBlock>(root);
    }

    // Enemies of a wave. climb and holdSide shape a Scout's path: level by default, diagonal with a climb, and
    // vertical when it also holds its side. prize is the path of the pickup it drops.
    static WaveTrigger.Slot Scout(float x, float y, float climb = 0f, bool holdSide = false, string prize = null) =>
        Foe(Phase2BBuilder.ScoutPath, x, y, prize, climb, holdSide);

    static WaveTrigger.Slot Sentry(float x, float y, string prize = null) => Foe(Phase2BBuilder.SentryPath, x, y, prize);
    static WaveTrigger.Slot Charger(float x, float y, string prize = null) => Foe(Phase2BBuilder.ChargerPath, x, y, prize);

    static WaveTrigger.Slot Foe(string prefab, float x, float y, string prize, float climb = 0f, bool holdSide = false) => new WaveTrigger.Slot
    {
        prefab = Phase3BBuilder.Enemy(prefab), position = new Vector2(x, y), climb = climb, holdSide = holdSide,
        drop = prize == null ? null : Phase3BBuilder.Prize(prize),
    };

    // Open canyon: four rows of ore, each closing one side, then a Scout pair once the way is clear.
    // The inner rock is the one that the route sweeps across the centre, so it is the smallest.
    static void BuildB03(GameObject root)
    {
        BlockRoot(root);
        float[] rows = { 25f, 45f, 65f, 85f };
        for (int i = 0; i < rows.Length; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Phase3BBuilder.Ore(root, $"Ore{i}A", i, new Vector3(side * 3f, 1.5f, rows[i]), 1.5f);
            Phase3BBuilder.Ore(root, $"Ore{i}B", i + 1, new Vector3(side * 3.1f, -1.4f, rows[i] + 1f), 1.45f);
            Phase3BBuilder.Ore(root, $"Ore{i}C", i, new Vector3(side * 0.9f, 0.4f * (i - 1.5f), rows[i] - 1f), 1.1f);
        }
        Phase3BBuilder.Wave(root, 122f, Scout(-3.2f, 1.3f), Scout(3f, -1.1f));
    }

    // Starts on checkpoint 1. Nothing happens for 3.5 s, then a patrol brings the laser back after a lost ship.
    // The gate stands clear of the gallery in A's avenue (z 60 to 110).
    static void BuildB07(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 64f, Scout(0.4f, 1.7f, prize: Phase3BBuilder.LaserUpgradePath),
            Scout(-3.1f, -1.9f), Scout(3.1f, 0.9f, -1.8f));
        Instance(Asset<GameObject>(Phase3BBuilder.GateHighPath), "Gate", root.transform, new Vector3(0f, 0f, 135f), Vector3.zero, Vector3.one);
    }

    // ---------- LabOrbital ----------

    // Copied once from the game scene, like the other labs. Delete it and rebuild to pick up A's latest scene.
    static void BuildLab()
    {
        if (!File.Exists(LabPath))
        {
            File.Copy(SampleScenePath, LabPath);
            AssetDatabase.ImportAsset(LabPath, ImportAssetOptions.ForceUpdate);
        }
        var open = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(LabPath);
        bool wasOpen = open.isLoaded;
        var scene = wasOpen ? open : EditorSceneManager.OpenScene(LabPath, OpenSceneMode.Additive);
        try
        {
            TileCreator route = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TileCreator>(true)).First();
            if (OrbitalEncounterLinks.Bind(route, new List<string>()) == 0) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
