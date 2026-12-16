using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Rebuild with -executeMethod OrbitalDistricts.Build after exporting ArtSource/World/world.py.
// Only the generated art prefabs are rewritten. Scene slots and encounters stay independent.
public sealed class OrbitalDistricts
{
    const string Root = "Assets/OrbitalWorld/";
    readonly Transform root;
    readonly List<Transform> ore = new();
    readonly Material alloy;
    readonly System.Random random;
    readonly Dictionary<string, Mesh> meshes = new();
    static readonly int[] Sides = { -1, 1 };

    OrbitalDistricts(string name, int seed)
    {
        random = new System.Random(seed);
        alloy = AssetDatabase.LoadAssetAtPath<Material>(Root + "Alloy.mat");
        if (!alloy) throw new InvalidOperationException("Missing Alloy.mat");
        root = new GameObject(name).transform;
    }

    Transform Place(string model, float x, float y, float z, float size = 1, float yaw = 0)
    {
        if (!meshes.TryGetValue(model, out var mesh))
        {
            string path = "Models/" + model + ".fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + path);
            if (!asset) asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/OrbitalPreview/" + path);
            if (!asset) throw new InvalidOperationException("Missing " + model);
            mesh = asset.GetComponentInChildren<MeshFilter>().sharedMesh;
            meshes.Add(model, mesh);
        }
        var piece = new GameObject($"{model} {root.childCount:D3}", typeof(MeshFilter), typeof(MeshRenderer));
        piece.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = alloy;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var t = piece.transform;
        t.SetParent(root, false);
        t.localPosition = new Vector3(x, y, z);
        t.localRotation = Quaternion.Euler(0, 180 + yaw, 0);
        t.localScale = Vector3.one * size;
        return t;
    }

    void Machine(string model, float x, float y, float z, OrbitalMachine.Motion motion,
        float speed, float phase = 0, float scale = 1)
    {
        var t = Place(model, x, y, z, scale, motion == OrbitalMachine.Motion.Transit && speed < 0 ? 180 : 0);
        t.gameObject.AddComponent<OrbitalMachine>().Configure(motion, speed, phase);
    }

    void Save(float density, int entrance = 0, int exit = 0)
    {
        var section = new SerializedObject(root.gameObject.AddComponent<OrbitalSection>());
        section.FindProperty("starDensity").floatValue = density;
        section.FindProperty("gallery").vector2Value = new Vector2(entrance, exit);
        section.FindProperty("lampInterval").floatValue = 10;
        var drifting = section.FindProperty("driftingOre");
        drifting.arraySize = ore.Count;
        for (int i = 0; i < ore.Count; i++)
            drifting.GetArrayElementAtIndex(i).objectReferenceValue = ore[i];
        section.ApplyModifiedPropertiesWithoutUndo();
        SavePrefab();
    }

    void SavePrefab()
    {
        string path = Root + root.name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, path, out bool ok);
        if (!ok) throw new InvalidOperationException("Could not save " + path);
    }

    void Deck(int from, int to)
    {
        for (int z = from + 5; z < to; z += 10) Place("Deck", 0, -4.65f, z);
    }

    void Pipes(int side, int from, int to, float y)
    {
        float x = side * 8.15f;
        Place("Valve", x, y, from + 1.4f);
        for (int z = from; z < to; z += 10)
        {
            // Stop the outer segments inside the housing so the valve grilles stay exposed.
            float start = z == from ? z + 1.4f : z;
            float end = z + 10 == to ? to - 1.4f : z + 10;
            var pipe = Place("PressureLine", x, y, (start + end) / 2);
            pipe.localScale = new Vector3(1, 1, (end - start) / 10);
        }
        Place("Valve", x, y, to - 1.4f, 1, 180);
    }

    void Rocks(int count)
    {
        foreach (int side in Sides)
        for (int i = 0; i < count; i++)
        {
            float radius = random.Next(8, 63) * .1f;
            float x = side * (random.Next(22, 38) + 1.65f * radius);
            var rock = Place("Ore" + i % 2, x, random.Next(-16, 11), random.Next(9, 141), radius);
            rock.Rotate(i * 42, i * 19, i * 29);
            ore.Add(rock);
        }
    }

    // Stepped skyline behind the service lane. Alternate deep gaps with much closer facades.
    void Skyline(bool industrial, bool distantOnly, params int[] crossings)
    {
        bool InLane(int z, float radius) => Array.Exists(crossings, lane => Mathf.Abs(lane - z) < radius + 2);
        foreach (int side in Sides)
        {
            for (int i = 0; i < 7; i++)
            {
                float scale = random.Next(13, 22) * .1f;
                int z = 12 + i * 21;
                if (!InLane(z, 7 * scale))
                    Place(i % 3 == 0 ? "Spire" : "TideTower", side * random.Next(31, 50),
                        random.Next(-24, -4), z, scale, side * random.Next(-23, 24));
            }
            if (distantOnly) continue;
            for (int i = 0; i < 10; ++i)
            {
                if ((i + side) % 4 == 0 || InLane(7 + 15 * i, 8)) continue;
                float scale = random.Next(8, 13) * .1f;
                float x = (11 + scale * 6 + random.Next(0, 5)) * side;
                string model = i % 3 == 1 ? "Silo" : industrial ? "Cooler" : "TideTower";
                Place(model, x, random.Next(-12, 4), 7 + 15 * i, scale);
            }
        }
    }

    void Bridge(int z, int direction, int height = 10)
    {
        Place("Skybridge", 0, height, z);
        // Two cars half a cycle apart. They fly free beyond the short supported stretch.
        for (int i = 0; i < 2; i++)
            Machine("Shuttle", 0, height + 1.1f, z, OrbitalMachine.Motion.Transit,
                12 * direction, 125 * i - direction * z);
    }

    void ServiceTower(int side, int z, bool crane)
    {
        float x = side * (crane ? 16 : 15);
        Place("Cooler", x, -4.78f, z, .9f);
        Machine(crane ? "Crane" : "Radar", x, 3.2f, z, OrbitalMachine.Motion.Spindle,
            side * (crane ? 15 : 41), z * 3);
    }

    void Mill(int side, int z, float y)
    {
        Place("Cooler", side * 16, y - 5, z);
        Machine("Mill", side * 15, y, z - 6, OrbitalMachine.Motion.Wheel, side * 31, z);
    }

    void Bore(bool amber, int from, int to)
    {
        string family = amber ? "Amber" : "Ice";
        for (int z = from; z < to; z += 10)
        {
            Place(family + "Bore", 0, 0, z + 5);
            if ((z - from) % 30 == 0)
                Machine(family + "Clutch", 0, 0, z + 1, OrbitalMachine.Motion.Wheel,
                    (z - from) % 60 == 0 ? 14 : -18, 3 * z);
        }
        Machine(family + "Clutch", 0, 0, to - 1, OrbitalMachine.Motion.Wheel, -11);
    }

    void Extraction()
    {
        Rocks(9);
        ServiceTower(1, 21, true);
        ServiceTower(-1, 48, false);
        Mill(1, 62, 1);
        Mill(-1, 96, -2);
        ServiceTower(1, 124, true);
        Pipes(1, 10, 70, -2);
        Pipes(-1, 70, 130, -3);
        Deck(40, 100);
        Save(.9f);
    }

    void Viaduct()
    {
        Skyline(false, true, 27, 81, 123);
        Deck(0, 60);
        Deck(90, 150);
        Pipes(-1, 0, 100, -1.6f);
        Pipes(1, 50, 150, 2.5f);
        Bridge(27, -1);
        Bridge(81, 1, -9);
        Bridge(123, -1);
        ServiceTower(1, 53, false);
        ServiceTower(-1, 106, true);
        Save(.73f);
    }

    void Avenue()
    {
        Skyline(false, false, 38);
        Deck(0, 150);
        Bridge(38, 1);
        Bore(false, 60, 110);
        Pipes(-1, 120, 150, -1.4f);
        Save(.55f, 60, 110);
    }

    void Freight()
    {
        Skyline(false, true, 30, 77, 115);
        Deck(0, 40);
        Deck(100, 150);
        Bridge(30, 1);
        Bridge(115, -1);
        ServiceTower(-1, 60, true);
        ServiceTower(1, 87, true);
        ServiceTower(-1, 136, false);
        Machine("Shuttle", 0, -9, 77, OrbitalMachine.Motion.Transit, 16, 0, 1.65f);
        Machine("Shuttle", 0, -9, 77, OrbitalMachine.Motion.Transit, 16, 125, 1.65f);
        Save(.69f);
    }

    void Gallery()
    {
        Skyline(false, true);
        Deck(0, 30);
        Deck(120, 150);
        Bore(false, 30, 120);
        ServiceTower(-1, 13, false);
        ServiceTower(1, 133, false);
        Save(.63f, 30, 120);
    }

    void Refinery()
    {
        Skyline(true, false, 88);
        Pipes(-1, 10, 70, 2);
        Pipes(1, 30, 120, -2.5f);
        Deck(0, 150);
        Bridge(88, -1);
        Save(.54f);
    }

    void Intake()
    {
        Skyline(true, true);
        ServiceTower(-1, 22, false);
        Mill(1, 29, 0);
        Bore(true, 50, 120);
        Mill(-1, 136, -1);
        Pipes(1, 120, 150, 2);
        // Continue the refinery deck across checkpoint 2 up to the mouth of the reactor.
        Deck(0, 50);
        Pipes(-1, 0, 40, -2.6f);
        Pipes(1, 0, 40, -2.6f);
        Save(.57f, 50, 120);
    }

    void Foundry()
    {
        Rocks(5);
        Deck(20, 130);
        Pipes(-1, 0, 80, 1);
        Pipes(1, 60, 150, -1);
        for (int i = 0; i < 5; i++)
            Mill(i % 2 == 0 ? 1 : -1, 16 + 28 * i, i % 3 - 1);
        Machine("AmberClutch", 0, 0, 47, OrbitalMachine.Motion.Wheel, 13);
        Machine("AmberClutch", 0, 0, 109, OrbitalMachine.Motion.Wheel, -19);
        Save(.74f);
    }

    // 06. The open mining belt gradually gives way to a suspended causeway.
    void Causeway()
    {
        Rocks(4);
        Deck(10, 150);
        foreach (int z in new[] { 33, 75, 117 })
            Place("LiftPier", 0, 0, z);
        ServiceTower(-1, 15, true);
        for (int i = 0; i < 6; i++)
        {
            int side = i % 2 == 0 ? 1 : -1;
            Place("TideTower", side * (44 - i * 4), -24 + 4 * i, 57 + 16 * i, 1.4f);
        }
        Bridge(53, 1, -11);
        Save(.8f);
    }

    // 11. Leave a view of the planet between the two observatories.
    void Vista()
    {
        Deck(0, 20);
        Deck(130, 150);
        foreach (int side in Sides)
        {
            int z = side < 0 ? 69 : 129;
            Place("Observatory", side * 23, -5, z, 1.5f);
            ServiceTower(-side, z - 10, false);
            for (int i = 0; i < 4; i++)
                Place("TideTower", side * (43 + 4 * (i % 2)), -19 + i * 4, 17 + 30 * i, 1.4f, side * 18);
            Machine("Shuttle", 0, -8, z - 25, OrbitalMachine.Motion.Transit, side * 22, z, 1.7f);
            Machine("Shuttle", 0, 11, z - 25, OrbitalMachine.Motion.Transit, -side * 14, z * 2);
        }
        Place("Spire", 16, -11, 24);
        Save(.95f);
    }

    // 14. Sheared magnets, interrupted pipework and tilted cooling stacks.
    void Breach()
    {
        Rocks(8);
        Deck(0, 30);
        Deck(110, 150);
        Pipes(-1, 0, 30, 2);
        Pipes(1, 110, 150, -1.5f);
        for (int i = 0; i < 5; i++)
        {
            int side = i % 2 == 0 ? 1 : -1;
            var cooler = Place("Cooler", side * 20, -7, 12 + i * 30, 1.2f);
            cooler.Rotate(Vector3.forward, side * (7 + i * 6));
            if (i > 0 && i < 4)
                Machine("Rupture", 0, 0, 12 + i * 30, OrbitalMachine.Motion.Wheel, side * (3 + i), i * 71);
        }
        Save(.82f);
    }

    // 15. Compress the spacing between successive amber beacons toward the shaft.
    void Alarm()
    {
        Skyline(true, true);
        Deck(0, 150);
        foreach (int z in new[] { 9, 39, 65, 87, 105, 119, 130, 139, 146 })
            Place("WarningRib", 0, 0, z);
        foreach (int side in Sides)
        {
            Pipes(side, 0, 150, -3.2f);
            for (int i = 0; i < 4; i++)
                Mill(side, 20 + i * 35, side * 1.5f);
        }
        Save(.37f);
    }

    // 16. The last 65 units are open so the boss chamber emerges well before the stop.
    void Approach()
    {
        Deck(0, 20);
        Bore(true, 20, 70);
        Machine("Turbine", 0, 0, 81, OrbitalMachine.Motion.Wheel, -9, 0, .66f);
        foreach (int side in Sides)
        {
            Place("Cooler", 16 * side, -6, 9);
            Place("Cooler", 20 * side, -8, 102, 1.5f);
            Pipes(side, 90, 130, -3.5f);
        }
        Save(.45f, 20, 70);
    }

    void Chamber()
    {
        // Warden holds at +26. Keep the centre clear all the way through his entrance.
        Place("Containment", 0, 0, 18);
        Place("Containment", 0, 0, 43);
        Machine("Turbine", 0, 0, 35, OrbitalMachine.Motion.Wheel, 4);
        Machine("Turbine", 0, 0, 55, OrbitalMachine.Motion.Wheel, -6, 11, .83f);
        Machine("Turbine", 0, 0, 72, OrbitalMachine.Motion.Wheel, 3, 0, .65f);
        // The chamber has no sector index or star field of its own.
        SavePrefab();
    }

    static void Make(string name, int seed, Action<OrbitalDistricts> build)
    {
        var district = new OrbitalDistricts(name, seed);
        try { build(district); }
        finally { Object.DestroyImmediate(district.root.gameObject); }
    }

    public static void Build()
    {
        Make("OuterBelt", 927, d => d.Extraction());
        Make("Viaduct", 44, d => d.Viaduct());
        Make("Avenue", 729, d => d.Avenue());
        Make("FreightYard", 732, d => d.Freight());
        Make("LightGallery", 210, d => d.Gallery());
        Make("Refinery", 825, d => d.Refinery());
        BuildIntake();
        Make("Foundry", 409, d => d.Foundry());
        BuildFinale();
    }

    public static void BuildIntake() => Make("AmberIntake", 981, d => d.Intake());

    public static void BuildFinale()
    {
        Make("Causeway", 608, d => d.Causeway());
        Make("Vista", 1108, d => d.Vista());
        Make("Breach", 1408, d => d.Breach());
        Make("Alarm", 1508, d => d.Alarm());
        Make("Approach", 1608, d => d.Approach());
        Make("ReactorChamber", 1708, d => d.Chamber());
    }
}
