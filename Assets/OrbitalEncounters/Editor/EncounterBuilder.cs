using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static BuilderKit;

// Builds B's orbital encounters through the Editor API: hazards dressed with A's meshes, the numbered blocks that
// A links into the route, and LabOrbital, a playable copy of the game scene that already uses them.
public static class EncounterBuilder
{
    const string Root = "Assets/OrbitalEncounters";
    public const string PrefabFolder = Root + "/Prefabs";
    public const string BlockFolder = Root + "/Blocks"; // read by OrbitalEncounterLinks
    public const string GateHighPath = PrefabFolder + "/OrbitalGateHigh.prefab";
    public const string B03Path = BlockFolder + "/B03.prefab";
    public const string B07Path = BlockFolder + "/B07.prefab";
    public const string LabPath = "Assets/Scenes/LabOrbital.unity";
    public static readonly string[] OrePaths = { PrefabFolder + "/OreHazard0.prefab", PrefabFolder + "/OreHazard1.prefab" };
    public static readonly string[] GeneratedPrefabs = OrePaths.Concat(new[] { GateHighPath, B03Path, B07Path }).ToArray();

    [MenuItem("Tools/Brecha/Build Phase-6B Encounters")]
    static void BuildFromMenu() => BuildAll(true);

    public static void BuildAllBatch() => RunBatch(() => BuildAll(false));

    public static void BuildAll(bool askBeforeOverwrite)
    {
        if (askBeforeOverwrite && GeneratedPrefabs.Any(File.Exists) && !EditorUtility.DisplayDialog("Brecha · Fase 6B",
                "Se reconstruirán los minerales, la compuerta y los bloques orbitales (se perderán sus ajustes manuales). " +
                "SampleScene no se modifica.", "Reconstruir", "Cancelar"))
            return;
        if (askBeforeOverwrite && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(PrefabFolder);
        Directory.CreateDirectory(BlockFolder);
        AssetDatabase.Refresh();

        var hull = Asset<Material>(HullMaterialPath);
        // Hazards first: the blocks hold instances of them, and Save never nests.
        for (int i = 0; i < OrePaths.Length; i++)
        {
            string mesh = $"Ore{i}";
            Save(OrePaths[i], root => BuildOre(root, mesh, hull));
        }
        Save(GateHighPath, root => BuildGate(root, Phase3BBuilder.GateHighPath, hull));
        Save(B03Path, BuildB03);
        Save(B07Path, BuildB07);
        AssetDatabase.SaveAssets();
        BuildLab();
    }

    // ---------- Hazards ----------

    // Unit radius: each instance sets its size through its scale.
    static void BuildOre(GameObject root, string mesh, Material hull)
    {
        root.layer = Layers.Hazard;
        var sphere = Get<SphereCollider>(root);
        sphere.isTrigger = true;
        sphere.center = Vector3.zero;
        sphere.radius = 1f;
        Renderer mineral = Model(OrbitalModels + mesh + ".fbx", "Mineral", root.transform, Vector3.zero, Vector3.zero,
            Vector3.one * 1.08f, hull, Layers.Hazard);
        Set(Get<RockHazard>(root), ("damage", 25), ("visual", mineral.transform), ("feedback", Phase3BBuilder.HazardFeedback(root)));
    }

    // Takes the hazard volumes from the phase 3B gate, so both always ask for the same manoeuvre.
    static void BuildGate(GameObject root, string source, Material hull)
    {
        root.layer = Layers.Default;
        foreach (SolidHazard beam in Asset<GameObject>(source).GetComponentsInChildren<SolidHazard>(true))
        {
            Vector3 size = beam.GetComponent<BoxCollider>().size;
            bool upper = beam.name == "BeamTop";
            GameObject node = Node(beam.name, root.transform, beam.transform.localPosition, Layers.Hazard);
            // One shutter half has height 1 from its pivot: hang it from the outer edge towards the opening.
            Renderer panel = Model(OrbitalModels + "Shutter.fbx", "Shutter", node.transform,
                new Vector3(0f, (upper ? 0.5f : -0.5f) * size.y, 0f), new Vector3(0f, 0f, upper ? 180f : 0f),
                new Vector3(size.x / 10f, size.y, 1f), hull, Layers.Hazard);
            Phase3BBuilder.Hazard(node, panel.transform, size);
        }
        Model(OrbitalModels + "Gantry.fbx", "Gantry", root.transform, Vector3.zero, Vector3.zero,
            new Vector3(0.845f, 1f, 1f), hull, Layers.Default);
    }

    // ---------- Blocks (local z: 0 at entry, 150 at exit) ----------

    static void BlockRoot(GameObject root)
    {
        root.layer = Layers.Default;
        Get<LevelBlock>(root);
    }

    static void Ore(GameObject root, string name, int variant, Vector3 at, float radius) =>
        Instance(Asset<GameObject>(OrePaths[variant % OrePaths.Length]), name, root.transform, at,
            new Vector3(at.x * 13f, at.y * 41f, at.z * 27f % 360f), Vector3.one * radius);

    // Open canyon: four rows of ore, each closing one side, then a Scout pair once the way is clear.
    static void BuildB03(GameObject root)
    {
        BlockRoot(root);
        float[] rows = { 25f, 45f, 65f, 85f };
        for (int i = 0; i < rows.Length; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Ore(root, $"Ore{i}A", i, new Vector3(side * 3f, 1.5f, rows[i]), 1.5f);
            Ore(root, $"Ore{i}B", i + 1, new Vector3(side * 3.1f, -1.4f, rows[i] + 1f), 1.45f);
            Ore(root, $"Ore{i}C", i, new Vector3(side * 0.9f, 0.4f * (i - 1.5f), rows[i] - 1f), 1.25f);
        }
        EnemyHealth scout = Phase3BBuilder.Enemy(Phase2BBuilder.ScoutPath);
        Phase3BBuilder.Wave(root, 122f, (scout, new Vector2(-3.2f, 1.3f), null), (scout, new Vector2(3f, -1.1f), null));
    }

    // Starts on checkpoint 1. Nothing happens for 3.5 s, then a patrol brings the laser back after a lost ship.
    // The gate stands clear of the gantries of A's avenue (z 65 to 120).
    static void BuildB07(GameObject root)
    {
        BlockRoot(root);
        EnemyHealth scout = Phase3BBuilder.Enemy(Phase2BBuilder.ScoutPath);
        Phase3BBuilder.Wave(root, 64f, (scout, new Vector2(0.4f, 1.7f), Phase3BBuilder.Prize(Phase3BBuilder.LaserUpgradePath)),
            (scout, new Vector2(-3.1f, -0.9f), null), (scout, new Vector2(3.1f, -0.9f), null));
        Instance(Asset<GameObject>(GateHighPath), "Gate", root.transform, new Vector3(0f, 0f, 135f), Vector3.zero, Vector3.one);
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
