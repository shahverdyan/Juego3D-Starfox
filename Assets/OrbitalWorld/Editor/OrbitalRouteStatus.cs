using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Read saved assets only. The approval and phase notes outside the two markers belong to the team.
public sealed class OrbitalRouteStatus : AssetPostprocessor
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string Document = "ESTADO_NIVEL.md";
    const string Begin = "<!-- ruta:inicio -->";
    const string End = "<!-- ruta:fin -->";
    static readonly string[] Zones = { "Cinturón minero", "Ciudad orbital y refinería", "Reactor" };
    static readonly int[] Goals = { 20, 29, 21 };
    static readonly Dictionary<string, string> Places = new()
    {
        ["LaunchDeck"] = "Pista de lanzamiento",
        ["RingGallery"] = "Anillos y galería azul",
        ["MineralCanyon"] = "Cañón de meteoros",
        ["OuterBelt"] = "Muelles de extracción",
        ["Foundry"] = "Maquinaria minera",
        ["Causeway"] = "Puente de acceso a la ciudad",
        ["Viaduct"] = "Conductos y puentes",
        ["Avenue"] = "Avenida orbital",
        ["FreightYard"] = "Plaza de carga",
        ["LightGallery"] = "Túnel de luces",
        ["Vista"] = "Panorámica de los observatorios",
        ["Refinery"] = "Torres de refrigeración",
        ["AmberIntake"] = "Colector ámbar",
        ["Breach"] = "Instalación averiada",
        ["Alarm"] = "Corredor de emergencia",
        ["Approach"] = "Entrada al reactor"
    };

    [InitializeOnLoadMethod]
    static void Watch()
    {
        EditorSceneManager.sceneSaved += scene => { if (scene.path == ScenePath) Schedule(); };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) Schedule();
        };
        Schedule();
    }

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] oldPaths)
    {
        if (imported.Concat(deleted).Concat(moved).Concat(oldPaths).Any(path =>
            path == ScenePath || (path.StartsWith("Assets/") && path.EndsWith(".prefab"))))
            Schedule();
    }

    static void Schedule()
    {
        // Coalesce bulk generation. Batch runs can invoke Refresh explicitly after generating assets.
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.delayCall -= Refresh;
        EditorApplication.delayCall += Refresh;
    }

    [MenuItem("Tools/Brecha/Actualizar estado del nivel")]
    public static void Refresh()
    {
        string path = Path.Combine(Application.dataPath, "..", Document);
        if (!File.Exists(path)) return;
        string original = File.ReadAllText(path);
        string newline = original.Contains("\r\n") ? "\r\n" : "\n";
        string before = original.Replace("\r\n", "\n");
        int start = before.IndexOf(Begin, StringComparison.Ordinal);
        int end = before.IndexOf(End, StringComparison.Ordinal);
        if (start < 0 || end < start || before.LastIndexOf(Begin, StringComparison.Ordinal) != start ||
            before.LastIndexOf(End, StringComparison.Ordinal) != end)
            throw new InvalidDataException("Revisa las marcas de ruta en " + Document);

        var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
        string rows;
        try
        {
            var run = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RunController>(true)).Single();
            rows = Report(new SerializedObject(run));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }

        string after = before.Substring(0, start + Begin.Length) + "\n\n" + rows.TrimEnd() + "\n\n" + before.Substring(end);
        if (before == after) return;
        File.WriteAllText(path, after.Replace("\n", newline), new UTF8Encoding(false));
        Debug.Log("Actualizado " + Document);
    }

    static string Seconds(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    static string Encounter(int index, LevelBlock block, bool mirror, out bool linked)
    {
        linked = false;
        if (!block || !block.gameObject.activeSelf) return "**Falta bloque activo**";
        if (index < 2) return block.name;
        string key = $"B{index + 1:D2}";
        string path = $"Assets/OrbitalEncounters/Blocks/{key}.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) return $"Plantilla · {block.name}";
        if (!prefab.activeSelf || !prefab.TryGetComponent<LevelBlock>(out var ready))
            return $"Revisar {key} · en uso {block.name}";
        if (block != ready) return $"Disponible {key} · en uso {block.name}";
        linked = !mirror;
        return mirror ? $"Revisar espejo {key}" : $"Enlazado {key}";
    }

    static string Report(SerializedObject run)
    {
        var route = (TileCreator)run.FindProperty("route").objectReferenceValue;
        var ship = (MoveShip)run.FindProperty("ship").objectReferenceValue;
        float speed = new SerializedObject(ship).FindProperty("forwardSpeed").floatValue;
        int first = run.FindProperty("firstCheckpoint").intValue;
        int second = run.FindProperty("secondCheckpoint").intValue;
        if (speed <= 0 || first <= 0 || first >= second || second >= route.Count)
            throw new InvalidDataException("Revisa la velocidad, los checkpoints o la ruta de SampleScene.");
        float span = LevelBlock.Length / speed;
        var savedRoute = new SerializedObject(route);
        var slots = savedRoute.FindProperty("blocks");
        var chamber = savedRoute.FindProperty("reactorChamber").objectReferenceValue as GameObject;
        var lines = new List<string>();
        var counts = new int[Zones.Length];
        var artUses = Enumerable.Range(0, route.Count).Select(route.SceneryAt).Where(a => a)
            .GroupBy(a => a).ToDictionary(g => g.Key, g => g.Count());
        int rockCount = 0, gateCount = 0, linked = 0;
        int built = 0;
        for (int i = 0; i < slots.arraySize; i++)
        {
            int zone = i < first ? 0 : i < second ? 1 : 2;
            if (i == 0 || i == first || i == second)
            {
                lines.Add("");
                lines.Add($"### {zone + 1}. {Zones[zone]}" + (zone > 0 ? $" · checkpoint {zone}" : ""));
                lines.Add("");
                lines.Add("| Tramo | Segundos | Escenario | Decorado A | Enemigos | Meteoros | Puertas | Encuentro B |");
                lines.Add("|---|---|---|---|---|---:|---:|---|");
            }
            var slot = slots.GetArrayElementAtIndex(i);
            var block = (LevelBlock)slot.FindPropertyRelative("block").objectReferenceValue;
            var art = route.SceneryAt(i);
            string place = !art ? "—" : Places.TryGetValue(art.name, out var label) ? label : art.name;
            bool ready = art && art.gameObject.activeSelf && art.GetComponentsInChildren<MeshFilter>().Any(m => m.sharedMesh);
            string construction = !ready ? "**Pendiente**" : artUses[art] > 1 ? "Repetido" : "Construido";
            if (ready && artUses[art] == 1) built++;
            bool mirror = slot.FindPropertyRelative("mirror").boolValue;
            var names = new List<string>();
            int rocks = 0, gates = 0;
            if (block && block.gameObject.activeSelf)
            {
                foreach (var wave in block.GetComponentsInChildren<WaveTrigger>().Where(w => w.enabled))
                foreach (var entry in wave.Slots)
                {
                    if (!entry.prefab) { names.Add("sin referencia"); continue; }
                    counts[zone]++;
                    names.Add(entry.prefab.name == "MantaScout" ? "Manta" :
                        entry.prefab.TryGetComponent<EnemyBehaviour>(out var enemy) ? enemy.Kind.ToString() : entry.prefab.name);
                }
                rocks = block.GetComponentsInChildren<RockHazard>().Length;
                gates = block.GetComponentsInChildren<SolidHazard>().Count(b => b.name == "BeamBottom"
                    && b.transform.parent && b.transform.parent.Find("BeamTop")?.GetComponent<SolidHazard>());
                rockCount += rocks;
                gateCount += gates;
            }
            string enemies = names.Count == 0 ? "—" : string.Join(", ", names.GroupBy(n => n).Select(g => $"{g.Count()} {g.Key}"));
            var status = Encounter(i, block, mirror, out bool isLinked);
            if (isLinked) linked++;
            lines.Add($"| {i + 1:D2} | {Seconds(i * span)}–{Seconds((i + 1) * span)} | {place} | {construction} | {enemies} | {rocks} | {gates} | {status} |");
        }
        var boss = run.FindProperty("warden").objectReferenceValue;
        lines.Add("");
        string arena = chamber && chamber.activeSelf && chamber.GetComponentInChildren<MeshRenderer>()
            ? $"Construida ({chamber.name})" : "**Falta la cámara del reactor**";
        lines.Add($"**Arena desde el segundo {Seconds(slots.arraySize * span)}** · {arena} · {(boss ? boss.name : "Falta el jefe")}.");
        lines.Add("");
        lines.Add("### Densidad de enemigos");
        lines.Add("");
        lines.Add("| Zona | Actuales | Objetivo 8B | Faltan |");
        lines.Add("|---|---:|---:|---:|");
        for (int i = 0; i < Zones.Length; i++)
            lines.Add($"| {Zones[i]} | {counts[i]} | {Goals[i]} | {Math.Max(0, Goals[i] - counts[i])} |");
        lines.Add($"| **Total** | **{counts.Sum()}** | **{Goals.Sum()}** | **{Math.Max(0, Goals.Sum() - counts.Sum())}** |");
        lines.Insert(0, $"**Integración** · {built} de {route.Count} tramos con decorado propio · {linked} de {slots.arraySize - 2} encuentros nuevos enlazados.");
        lines.Insert(0, "");
        lines.Insert(0, $"**{route.Count} tramos de {Seconds(span)} s** · {counts.Sum()} enemigos comunes · {rockCount} meteoros peligrosos · {gateCount} compuertas.");
        return string.Join("\n", lines);
    }
}
