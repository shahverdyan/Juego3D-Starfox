using System;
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
    public static string BlockPath(int number) => $"{BlockFolder}/B{number:D2}.prefab";
    public const string LabPath = "Assets/Scenes/LabOrbital.unity";

    // Blocks 1 and 2 are A's (Launch and Collector).
    static readonly SortedDictionary<int, Action<GameObject>> Builders = new SortedDictionary<int, Action<GameObject>>
    {
        { 3, BuildB03 }, { 4, BuildB04 }, { 5, BuildB05 }, { 6, BuildB06 }, { 7, BuildB07 },
        { 8, BuildB08 }, { 9, BuildB09 }, { 10, BuildB10 }, { 11, BuildB11 }, { 12, BuildB12 },
        { 13, BuildB13 }, { 14, BuildB14 }, { 15, BuildB15 }, { 16, BuildB16 },
    };
    public static readonly int[] Numbers = Builders.Keys.ToArray();
    public static readonly string[] GeneratedPrefabs = Numbers.Select(BlockPath).ToArray();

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

        foreach (var block in Builders) Save(BlockPath(block.Key), block.Value);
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

    // Alternate a high/low leading rock, then sweep the centre ahead of the large pair.
    // All four leave the same outside lane open throughout their drift.
    static void OreRow(GameObject root, int index, float z, float side)
    {
        bool high = index % 2 == 0;
        Phase3BBuilder.Ore(root, $"Ore{index}A", index, new Vector3(side * 3f, 1.72f, z), high ? 1.63f : 1.43f);
        Phase3BBuilder.Ore(root, $"Ore{index}B", index + 1, new Vector3(side * 3.1f, -1.72f, z + 1f), high ? 1.38f : 1.64f);
        Phase3BBuilder.Ore(root, $"Ore{index}C", index, new Vector3(side * .9f, .4f * (index - 1.5f), z - 2f), 1.1f);
        Phase3BBuilder.Ore(root, $"Ore{index}D", index + 1, new Vector3(side * 1.1f, high ? 1.9f : -1.9f, z - 5f),
            high ? .57f : .76f);
    }

    static void Gate(GameObject root, bool high, float z, string name = null) =>
        Instance(Asset<GameObject>(high ? Phase3BBuilder.GateHighPath : Phase3BBuilder.GateLowPath), name ?? $"Gate{z:0}",
            root.transform, new Vector3(0f, 0f, z), Vector3.zero, Vector3.one);

    // Open canyon: four rows of ore, each closing one side, then a Scout pair once the way is clear.
    static void BuildB03(GameObject root)
    {
        BlockRoot(root);
        float[] rows = { 25f, 45f, 65f, 85f };
        for (int i = 0; i < rows.Length; i++)
            OreRow(root, i, rows[i], i % 2 == 0 ? -1f : 1f);
        Phase3BBuilder.Wave(root, 122f, Scout(-3.2f, 1.3f), Scout(3f, -1.1f));
    }

    // Extraction docks: the first Sentry comes alone, so its burst can be learnt, and pays with a bomb.
    static void BuildB04(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 45f, Sentry(2.8f, -1.8f, Phase3BBuilder.BombCellPath));
        OreRow(root, 0, 70f, -1f);
        // Clear the approach before the first turret comes into view at local Z 16.
        Phase3BBuilder.Ore(root, "Ore1A", 0, new Vector3(2.35f, 1.1f, 8f), 1.26f);
        Phase3BBuilder.Ore(root, "Ore1B", 1, new Vector3(1.12f, -1.35f, 12f), .64f);
        Phase3BBuilder.Wave(root, 105f, Sentry(-2.8f, -1.8f), Scout(-3.2f, 1.5f), Scout(3.4f, -1.3f));
    }

    // Mining machinery: the laser falls on the right, just before the ore that closes that side.
    // Grabbing it means crossing back in time; staying left is safe.
    static void BuildB05(GameObject root)
    {
        BlockRoot(root);
        OreRow(root, 0, 24f, -1f);
        Phase3BBuilder.Wave(root, 62f, Sentry(2.8f, -1.8f, Phase3BBuilder.LaserUpgradePath));
        OreRow(root, 1, 72f, 1f);
        Phase3BBuilder.Wave(root, 86f, Scout(3.2f, 1.9f, -1.6f), Scout(-3.4f, -1.6f));
        Phase3BBuilder.Wave(root, 126f, Scout(3f, 2f, -4f, holdSide: true), Scout(-3.2f, 1.7f));
    }

    // Bridge to the city: the first Charger, also alone, then a chase that brings the shield before the checkpoint.
    static void BuildB06(GameObject root)
    {
        BlockRoot(root);
        OreRow(root, 0, 24f, 1f);
        Phase3BBuilder.Ore(root, "Ore1A", 1, new Vector3(-1.12f, 1.35f, 42f), .83f);
        Phase3BBuilder.Ore(root, "Ore1B", 0, new Vector3(-2.35f, -1.1f, 46f), 1.41f);
        Phase3BBuilder.Wave(root, 70f, Charger(0f, 0f));
        Phase3BBuilder.Wave(root, 96f, Scout(-3f, 1.4f, prize: Phase3BBuilder.SupplyRingPath), Scout(-6.5f, -0.8f));
        Gate(root, true, 140f);
    }

    // Starts on checkpoint 1. Nothing happens for 3.5 s, then a patrol brings the laser back after a lost ship.
    // The gate stands clear of the gallery in A's avenue (z 60 to 110).
    static void BuildB07(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 64f, Scout(0.4f, 1.7f, prize: Phase3BBuilder.LaserUpgradePath),
            Scout(-3.1f, -1.9f), Scout(3.1f, 0.9f, -1.8f));
        Gate(root, true, 135f, "Gate");
    }

    // Ducts and bridges: high gate, low gate, then a lone Sentry as a pause to aim.
    static void BuildB08(GameObject root)
    {
        BlockRoot(root);
        Gate(root, true, 30f);
        Gate(root, false, 62f);
        Phase3BBuilder.Wave(root, 92f, Sentry(2.8f, -1.8f));
        Phase3BBuilder.Wave(root, 118f, Scout(-3f, 2f), Scout(3.4f, 0.2f), Scout(-5f, -1.6f));
    }

    // Freight yard: no obstacles, so there is always a way out of the crossfire.
    static void BuildB09(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 50f, Sentry(2.8f, -1.8f), Scout(3.2f, 1.5f));
        Phase3BBuilder.Wave(root, 95f, Sentry(-2.8f, -1.8f), Scout(-3.2f, 1.9f), Scout(3.2f, -1.9f, 1.3f),
            Scout(3f, 2.1f, -3.4f, holdSide: true));
    }

    // Tunnel between two gates. The last pair waits at the exit and flies into block 11.
    static void BuildB10(GameObject root)
    {
        BlockRoot(root);
        Gate(root, false, 20f);
        Phase3BBuilder.Wave(root, 75f, Charger(0f, 0f, Phase3BBuilder.BombCellPath), Scout(3f, -1.9f, 3.8f, holdSide: true));
        // A second telegraph 2.2 seconds later, with room to dodge before the exit gate.
        Phase3BBuilder.Wave(root, 97f, Charger(-2f, 1f));
        Gate(root, true, 126f);
        Phase3BBuilder.Wave(root, 147f, Scout(-2.8f, -2f, 4f, holdSide: true), Scout(2.8f, 2f, -4f, holdSide: true));
    }

    // City view: two charges two seconds apart, then Scouts.
    static void BuildB11(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 45f, Charger(-2f, 1f));
        Phase3BBuilder.Wave(root, 65f, Charger(2f, -1f), Scout(3.2f, 1.9f, -2.5f));
        Phase3BBuilder.Wave(root, 95f, Scout(-3.2f, 2.1f, -2.2f), Scout(-3.4f, 0.1f, -2.2f));
        Phase3BBuilder.Wave(root, 125f, Scout(-3f, -2f, 4f, holdSide: true), Scout(3.2f, -1.7f));
    }

    // Cooling towers: short fight, the shield, and a calm end before checkpoint 2.
    static void BuildB12(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 40f, Sentry(2.8f, -1.8f), Scout(-3.2f, -0.5f, 2.4f));
        Phase3BBuilder.Wave(root, 95f, Sentry(2.8f, -1.8f), Scout(3.2f, 1.6f, prize: Phase3BBuilder.SupplyRingPath), Scout(-3.4f, -1.2f));
    }

    // Starts on checkpoint 2, with the same calm as block 7. The Charger in the tunnel brings the laser back.
    static void BuildB13(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 70f, Charger(0f, 0f, Phase3BBuilder.LaserUpgradePath));
        Phase3BBuilder.Wave(root, 124f, Scout(-3.2f, -1.9f, 1.6f), Scout(3.4f, 1.6f));
    }

    // Broken plant: every row of ore is behind the ship before the next Sentry appears.
    static void BuildB14(GameObject root)
    {
        BlockRoot(root);
        OreRow(root, 0, 25f, -1f);
        OreRow(root, 1, 45f, 1f);
        Phase3BBuilder.Wave(root, 75f, Sentry(2.8f, -1.8f));
        OreRow(root, 2, 84f, -1f);
        Phase3BBuilder.Wave(root, 115f, Sentry(-2.8f, -1.8f), Scout(3f, -1.2f), Scout(6.5f, 1f));
    }

    // Emergency lights: the difficulty peak, staggered so that two charges never overlap.
    static void BuildB15(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 30f, Charger(0f, 0f));
        Phase3BBuilder.Wave(root, 62f, Sentry(2.8f, -1.8f), Scout(-3f, 2f, -4f, holdSide: true), Scout(3.2f, 1.7f));
        Phase3BBuilder.Wave(root, 84f, Charger(-2f, 0f), Scout(3.2f, 1.7f));
        Phase3BBuilder.Wave(root, 115f, Scout(3.2f, -2.1f, 2.2f), Scout(3.4f, -0.1f, 2.2f));
    }

    // Last stretch: everything ends well before the arena, which deletes whatever is still alive.
    static void BuildB16(GameObject root)
    {
        BlockRoot(root);
        Phase3BBuilder.Wave(root, 22f, Scout(-3f, -2.1f, 3.4f, holdSide: true), Scout(0f, 0.2f, 1.9f, holdSide: true),
            Scout(3f, 2.1f, -4f, holdSide: true)); // inside the shaft (z 20 to 70): nobody crosses it
        Phase3BBuilder.Wave(root, 70f, Sentry(2.8f, -1.8f));
        Phase3BBuilder.Wave(root, 95f, Charger(0f, 0f, Phase3BBuilder.SupplyRingPath), Scout(-3f, 1.9f, -3.8f, holdSide: true));
        Gate(root, false, 130f);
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
