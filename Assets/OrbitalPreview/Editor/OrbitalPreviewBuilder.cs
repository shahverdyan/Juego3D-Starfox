using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Build a separate, disposable scene. The course, the F5 prefabs and the build list stay untouched.
public static class OrbitalPreviewBuilder
{
    const string Root = "Assets/OrbitalPreview/";
    const string Output = Root + "Generated/";
    public const string PreviewScene = Output + "DiqueOrbital.unity";
    static Material enamel;

    static T Asset<T>(string path) where T : Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new System.IO.FileNotFoundException(path);

    static Material Finish(string file, string shader)
    {
        string path = Output + file + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    static void Ref(Object owner, string key, Object value)
    {
        var so = new SerializedObject(owner);
        so.FindProperty(key).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Refs(Object owner, string key, params Object[] values)
    {
        var so = new SerializedObject(owner);
        var list = so.FindProperty(key);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject Clone(string path, Transform parent = null)
    {
        var copy = Object.Instantiate(Asset<GameObject>("Assets/Prefabs/" + path + ".prefab"), parent, false);
        copy.name = path.Split('/').Last();
        return copy;
    }

    static T Save<T>(GameObject instance, string name) where T : Component
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, Output + name + ".prefab");
        Object.DestroyImmediate(instance);
        return prefab.GetComponent<T>();
    }

    static Transform Model(Transform parent, string name, float x, float y, float z, float size = 1)
    {
        var source = Asset<GameObject>(Root + "Models/" + name + ".fbx");
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.layer = parent.gameObject.layer;
        go.GetComponent<MeshFilter>().sharedMesh = source.GetComponentInChildren<MeshFilter>().sharedMesh;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = enamel;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var t = go.transform;
        t.SetParent(parent, false);
        t.localPosition = new Vector3(x,y,z);
        t.localScale = Vector3.one * size;
        // The FBX importer reverses the authored forward axis.
        t.localRotation = Quaternion.Euler(0,180,0);
        return t;
    }

    static void ReplaceShip(MoveShip ship)
    {
        var flight = ship.GetComponent<ShipVisuals>();
        var old = (Transform)new SerializedObject(flight).FindProperty("hullModel").objectReferenceValue;
        foreach (var r in old.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
        const float scale = .53f;
        var hull = Model(old.parent, "Swift", 0, -.025f, 0, scale);
        Ref(flight, "hullModel", hull);
        foreach (var t in ship.GetComponentsInChildren<TrailRenderer>())
            t.transform.localPosition = new Vector3(Mathf.Sign(t.transform.localPosition.x)*.252f*scale, -.025f, -.666f*scale);

        var ui = Object.FindAnyObjectByType<GameUI>();
        var display = (Transform)new SerializedObject(ui).FindProperty("displayShip").objectReferenceValue;
        foreach (var r in display.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
        Model(display, "Swift", 0,0,0,1.31f);
    }

    static EnemyHealth Manta()
    {
        var go = Clone("Enemies/Scout");
        var visual = go.transform.Find("Visual");
        foreach (var r in visual.GetComponentsInChildren<MeshRenderer>())
            if (r.name != "Eye") r.enabled = false;
        var eye = visual.Find("Eye");
        eye.localPosition = new Vector3(0,0,-.644f);
        eye.localScale = new Vector3(.21f,.19f,.095f);
        var model = Model(visual,"Manta",0,0,0);
        Refs(go.GetComponent<EnemyHitReaction>(),"flashRenderers",model.GetComponent<MeshRenderer>());
        return Save<EnemyHealth>(go,"MantaScout");
    }

    static void Gate(Transform block, float z, bool high)
    {
        var gate = Clone(high ? "Level/GateHigh" : "Level/GateLow",block);
        gate.transform.localPosition = Vector3.forward*z;
        foreach (var r in gate.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
        foreach (var beam in gate.GetComponentsInChildren<SolidHazard>())
        {
            bool upper = beam.name == "BeamTop";
            var size = beam.GetComponent<BoxCollider>().size;
            var panel = Model(beam.transform,"Shutter",0,(upper ? .5f : -.5f)*size.y,0);
            panel.localScale = new Vector3(size.x/10,size.y,1);
            if (upper) panel.Rotate(0,0,180);
        }
        var support = Model(gate.transform,"Gantry",0,0,0);
        support.localScale = new Vector3(.845f,1,1);
    }

    static void Ore(Transform block, int variant, float x, float y, float z, float radius)
    {
        var go = Clone("RockHazard6", block);
        go.transform.localPosition = new Vector3(x,y,z);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
        go.GetComponent<SphereCollider>().radius = radius;
        var mineral = Model(go.transform,"Ore"+variant,0,0,0,radius*1.08f);
        mineral.Rotate(13*x,27*z,15*y);
        Ref(go.GetComponent<RockHazard>(),"visual", mineral);
    }

    static void Patrol(Transform block, EnemyHealth scout, float z, string prize, params Vector2[] positions)
    {
        var wave = new GameObject("Patrol "+z);
        wave.transform.SetParent(block,false);
        wave.transform.localPosition = Vector3.forward*z;
        var so = new SerializedObject(wave.AddComponent<WaveTrigger>());
        var slots = so.FindProperty("slots");
        slots.arraySize = positions.Length;
        for (int i = 0; i < positions.Length; i++)
        {
            var slot = slots.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("prefab").objectReferenceValue = scout;
            slot.FindPropertyRelative("position").vector2Value = positions[i];
            if (i==0 && prize!=null)
                slot.FindPropertyRelative("drop").objectReferenceValue =
                    Asset<GameObject>("Assets/Prefabs/Pickups/"+prize+".prefab").GetComponent<Pickup>();
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Course()
    {
        var scout = Manta();
        var a = new GameObject("Launch",typeof(LevelBlock)).transform;
        Patrol(a,scout,53,"LaserUpgrade",new Vector2(3.1f,.9f),new Vector2(-3.2f,-1.2f));
        Gate(a,86,true);
        Ore(a,0,-2.4f,1.1f,111,1.48f);
        Ore(a,1,1.95f,-1.5f,123,1.43f);
        Ore(a,1,-1.02f,-1.48f,107,.57f);
        Ore(a,0,1.16f,1.15f,127,.77f);
        Patrol(a,scout,147,"SupplyRing",new Vector2(-3.5f,1.5f),new Vector2(3.2f,-.5f));
        var b = new GameObject("Collector",typeof(LevelBlock)).transform;
        Ore(b,1,2.4f,.9f,22,1.53f);
        Ore(b,0,-1.6f,-.6f,37,1.27f);
        Ore(b,0,1f,-1.4f,18,.7f);
        Ore(b,1,-.99f,1.63f,41,.63f);
        Gate(b,62,false);
        Patrol(b,scout,104,"BombCell",new Vector2(3.8f,.3f),new Vector2(-3.6f,-1.35f));
        Gate(b,139,true);
        var route = new SerializedObject(Object.FindAnyObjectByType<TileCreator>());
        var list = route.FindProperty("blocks");
        list.GetArrayElementAtIndex(0).FindPropertyRelative("block").objectReferenceValue = Save<LevelBlock>(a.gameObject,"Launch");
        list.GetArrayElementAtIndex(1).FindPropertyRelative("block").objectReferenceValue = Save<LevelBlock>(b.gameObject,"Collector");
        route.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform Dust(Transform parent)
    {
        var go = new GameObject("Ice particles");
        go.transform.SetParent(parent,false);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.startSize = new ParticleSystem.MinMaxCurve(.012f,.04f);
        main.startColor = new Color(.56f,.86f,1,.62f);
        main.startLifetime = 3;
        main.startSpeed = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.prewarm = true;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(23,14,7);
        var emission = particles.emission;
        emission.rateOverTime = 87;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Finish("Ice","Sprites/Default");
        return go.transform;
    }

    static void Dock(MoveShip ship)
    {
        var dock = new GameObject("Orbital preview").AddComponent<OrbitalDock>();
        var port = new GameObject("Dique 07").transform;
        port.SetParent(dock.transform,false);
        var rings = new List<Object>();
        for (int z=-5; z<300; z+=10)
        {
            if (z>95 && z<195) continue;
            Model(port,"Deck",0,-3.96f,z);
        }
        foreach (float z in new[]{-1f, 19, 57, 198, 227, 238, 249, 260})
            Model(port,"Gantry",0,0,z);
        foreach (float z in new[]{36f, 99, 121, 163, 187, 273})
        {
            var pivot = new GameObject("Rotor").transform;
            pivot.SetParent(port,false);
            pivot.localPosition = Vector3.forward*z;
            Model(pivot,"Collector",0,0,0,z==163 ? 1.48f : 1);
            rings.Add(pivot);
        }
        // Alternating walls, an exposed ore field, then a short roofed transfer gallery.
        var random = new System.Random(33);
        foreach (int side in new[]{-1,1})
        {
            for (int i=0;i<24;i++)
            {
                float z=i*13-5;
                bool outer = z>94 && z<192;
                if (outer || (side<0 && (i<4 || i%3==0))) continue;
                float size = .82f + (float)random.NextDouble()*.57f;
                Model(port,i%3==0?"Spire":"Silo",side*(8.1f+size*4.3f),random.Next(-10,1),z,size);
            }
            for (int i=0; i<31; i++)
            {
                float z=i*11;
                bool open = z>105 && z<182;
                Model(port,i%4==0?"Spire":"Silo",side*random.Next(24,56),random.Next(-24,-8)-(open?18:0),z,1.66f);
            }
            for (int i=0;i<19;i++)
            {
                float size = random.Next(10,61)*.1f;
                float z = random.Next(96,198);
                float y = random.Next(-12,10);
                if (side<0 && z>114 && z<184) y-=12;
                var ore = Model(port,"Ore"+i%2,side*(random.Next(9,29)+size),y,z,size);
                ore.Rotate(i*173,i*43,i*81);
            }
        }
        for (int i=0; i<4; i++)
        {
            var roof = Model(port,"Deck",0,7.8f,228+i*10);
            roof.Rotate(0,0,180);
        }
        Ref(dock,"pilot",ship);
        Ref(dock,"scenery",port);
        Refs(dock,"rotors",rings.ToArray());
        Ref(dock,"dust",Dust(port));
        port.gameObject.SetActive(false);
    }

    [MenuItem("Tools/Brecha/Orbital Preview - Generate and open")]
    public static void Generate()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(Output.TrimEnd('/')))
            AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Generated");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        if (!EditorSceneManager.SaveScene(scene,PreviewScene,true))
            throw new System.IO.IOException(PreviewScene);
        scene = EditorSceneManager.OpenScene(PreviewScene);
        enamel = Finish("Enamel","Orbital/Enamel");
        RenderSettings.skybox = Finish("Planet","Orbital/Cobalt");
        var sky = Object.FindAnyObjectByType<Skybox>();
        if (sky) sky.material = RenderSettings.skybox;
        var ship = Object.FindAnyObjectByType<MoveShip>();
        ReplaceShip(ship);
        Course();
        Dock(ship);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException(PreviewScene);
        AssetDatabase.SaveAssets();
        Debug.Log("ORBIT saved "+scene.path);
    }
}
