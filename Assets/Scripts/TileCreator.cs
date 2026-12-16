using UnityEngine;

// The children of this object belong to the current run only (blocks and arches).
public class TileCreator : MonoBehaviour
{
    [System.Serializable]
    struct Entry
    {
        public LevelBlock block;
        public bool mirror;
        public OrbitalSection scenery;
    }

    [SerializeField] Entry[] blocks;
    [SerializeField] GameObject reactorChamber;
    [SerializeField, Min(30)] float previewDistance = 120f;
    [SerializeField] OrbitalObstacleMotion.Settings obstacles = new();

    PlayerHealth player;
    MoveShip pilot;
    Transform tempRoot, view, chamber;
    int next;

    public int Count => blocks.Length;
    public float StartZ(int index) => transform.position.z + index * LevelBlock.Length;
    public OrbitalSection SceneryAt(int index) => index >= 0 && index < Count ? blocks[index].scenery : null;

    public void Begin(PlayerHealth ship, Transform temporary, Transform cameraTransform, int firstBlock)
    {
        player = ship;
        pilot = ship.GetComponent<MoveShip>();
        tempRoot = temporary;
        view = cameraTransform;
        next = firstBlock;
        // Rebuild synchronously under the fade, even if the interpolated ship has not moved yet.
        LoadAhead(StartZ(firstBlock));
    }

    // The chamber is a sibling of block 16, so unloading that block leaves the skyline intact.
    public void PrepareArena()
    {
        if (reactorChamber && !chamber)
            chamber = Instantiate(reactorChamber, Vector3.forward * StartZ(Count), Quaternion.identity, transform).transform;
    }

    public void Clear(bool keepArena = false)
    {
        player = null;
        pilot = null;
        if (!keepArena) chamber = null;
        ClearChildren(transform, chamber);
    }

    public static void ClearChildren(Transform root, Transform keep = null)
    {
        // Destroy is deferred. Disable colliders and wave triggers before moving the ship.
        foreach (Transform child in root)
        {
            if (child == keep) continue;
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    void Update()
    {
        // Begin seeds the route during the fade. Only physical flight advances it.
        if (pilot && pilot.isActiveAndEnabled && !player.Destroyed) LoadAhead(pilot.RailZ);
    }

    void LoadAhead(float z)
    {
        float limit = z + previewDistance;
        while (next < Count && StartZ(next) <= limit)
        {
            Entry entry = blocks[next];
            var position = new Vector3(0, 0, StartZ(next));
            LevelBlock block = Instantiate(entry.block, position, Quaternion.identity, transform);
            block.Setup(player, tempRoot, entry.mirror);
            OrbitalObstacleMotion.Install(block, player, obstacles);
            block.gameObject.AddComponent<TileDestroy>().Track(view, pilot);
            // Art has its own orientation and lifetime follows the encounter, even on a checkpoint jump.
            if (entry.scenery) Instantiate(entry.scenery, block.transform, false);
            next++;
        }
        if (StartZ(Count) <= limit) PrepareArena();
    }
}
