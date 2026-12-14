using UnityEngine;

// One camera-facing quad per glint, uploaded once. Motion comes from the actual camera pose.
// The world-space star field wraps in depth, so no frame history survives a checkpoint jump.
[DefaultExecutionOrder(80)]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class OrbitalFlight : MonoBehaviour
{
    [SerializeField] MoveShip pilot;
    [SerializeField] RunController run;
    [SerializeField] TileCreator route;
    [SerializeField, Range(100, 3000)] int distantStars = 1250;
    [SerializeField, Range(50, 1500)] int iceCrystals = 480;
    [SerializeField, Range(0, 1)] float intensity = .85f;
    [SerializeField, Range(0, 1)] float galleryDensity = .08f;
    [SerializeField, Min(0)] float rollStreak = 1.7f;

    static readonly int Flight = Shader.PropertyToID("_OrbitalFlight");
    static readonly int Pilot = Shader.PropertyToID("_OrbitalPilot");
    static readonly int Gallery = Shader.PropertyToID("_OrbitalGallery");
    Mesh field;
    MeshRenderer stars;

    void Awake()
    {
        stars = GetComponent<MeshRenderer>();
        stars.enabled = false;
        field = MakeField(distantStars, iceCrystals);
        GetComponent<MeshFilter>().sharedMesh = field;
    }

    void OnDestroy()
    {
        if (field) Destroy(field);
    }

    void OnDisable()
    {
        if (stars) stars.enabled = false;
        Shader.SetGlobalVector(Flight, Vector4.zero);
        Shader.SetGlobalVector(Pilot, Vector4.zero);
        Shader.SetGlobalVector(Gallery, Vector4.zero);
    }

    // Blend over the last 16 units before a boundary. A change of sector never flashes.
    public static float Density(TileCreator route, float z, float inside, out Vector4 lights)
    {
        lights = Vector4.zero;
        if (z < route.StartZ(0) || z >= route.StartZ(route.Count)) return 0f;
        float progress = (z - route.StartZ(0)) / LevelBlock.Length;
        int i = Mathf.FloorToInt(progress);
        var here = route.SceneryAt(i);
        var next = route.SceneryAt(i + 1);
        float localZ = (progress - i) * LevelBlock.Length;
        float density = Mathf.SmoothStep(here ? here.StarDensity : 1, next ? next.StarDensity : 0,
            Mathf.InverseLerp(LevelBlock.Length - 16, LevelBlock.Length, localZ));
        if (here && here.HasGallery) lights = here.Lighting(route.StartZ(i));
        else if (next && next.HasGallery) lights = next.Lighting(route.StartZ(i+1));
        if (lights.w == 0) return density;
        float cover = Mathf.Min(z - lights.x, lights.y - z);
        return Mathf.SmoothStep(density, inside, Mathf.InverseLerp(-6, 3, cover));
    }

    void LateUpdate()
    {
        bool active = pilot.gameObject.activeInHierarchy;
        bool moving = active && run.Current == RunController.State.Flight;
        float z = active ? pilot.transform.position.z : route.StartZ(0);
        float density = Density(route, z, galleryDensity, out Vector4 lights);
        float progress = Mathf.InverseLerp(route.StartZ(0), route.StartZ(route.Count), z);
        float roll = moving && pilot.Rolling ? Mathf.Sin(Mathf.Abs(pilot.RollAngle) * Mathf.Deg2Rad * .5f) : 0;
        stars.enabled = moving && density > .001f;
        Shader.SetGlobalVector(Flight, new Vector4(moving ? intensity*density : 0, rollStreak*roll, progress, 0));
        Shader.SetGlobalVector(Pilot, active ? pilot.transform.position : Vector3.zero);
        Shader.SetGlobalVector(Gallery, active ? lights : Vector4.zero);
    }

    static Mesh MakeField(int farCount, int nearCount)
    {
        int count = farCount + nearCount;
        var rng = new System.Random(704);
        var seeds = new Vector3[count * 4];
        var corners = new Vector2[seeds.Length];
        var sizes = new Vector2[seeds.Length];
        var indices = new int[count * 6];
        for (int i = 0; i < count; ++i)
        {
            var seed = new Vector3((float)rng.NextDouble()-.5f, (float)rng.NextDouble()-.5f, (float)rng.NextDouble());
            var size = new Vector2((float)rng.NextDouble(), i < farCount ? 0 : 1);
            int v = i * 4;
            for (int j = 0; j < 4; ++j)
            {
                seeds[v+j] = seed;
                sizes[v+j] = size;
                corners[v+j] = new Vector2((j & 1)*2-1, (j & 2)-1);
            }
            int k = i * 6;
            indices[k] = v;
            indices[k+1] = indices[k+4] = v+1;
            indices[k+2] = indices[k+3] = v+2;
            indices[k+5] = v+3;
        }
        var mesh = new Mesh { name = "Orbital ice and starlight", vertices = seeds, uv = corners, uv2 = sizes, triangles = indices };
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
        mesh.UploadMeshData(true);
        return mesh;
    }
}
