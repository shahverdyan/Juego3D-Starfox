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
    [SerializeField, Min(30)] float previewDistance = 120f;
    [SerializeField] OrbitalObstacleMotion.Settings obstacles = new();

    PlayerHealth player;
    Transform tempRoot, view;
    int next;

    public int Count => blocks.Length;
    public float StartZ(int index) => transform.position.z + index * LevelBlock.Length;
    public OrbitalSection SceneryAt(int index) => index >= 0 && index < Count ? blocks[index].scenery : null;

    public void Begin(PlayerHealth ship, Transform temporary, Transform cameraTransform, int firstBlock)
    {
        player = ship;
        tempRoot = temporary;
        view = cameraTransform;
        next = firstBlock;
        LoadAhead();
    }

    public void Clear()
    {
        player = null;
        ClearChildren(transform);
    }

    public static void ClearChildren(Transform root)
    {
        // Destroy is deferred. Disable colliders and wave triggers before moving the ship.
        foreach (Transform child in root)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    void Update()
    {
        if (player && !player.Destroyed) LoadAhead();
    }

    void LoadAhead()
    {
        float limit = player.transform.position.z + previewDistance;
        while (next < Count && StartZ(next) <= limit)
        {
            Entry entry = blocks[next];
            var position = new Vector3(0, 0, StartZ(next));
            LevelBlock block = Instantiate(entry.block, position, Quaternion.identity, transform);
            block.Setup(player, tempRoot, entry.mirror);
            OrbitalObstacleMotion.Install(block, player, obstacles);
            block.gameObject.AddComponent<TileDestroy>().Track(view, player.transform);
            // Art has its own orientation and lifetime follows the encounter, even on a checkpoint jump.
            if (entry.scenery) Instantiate(entry.scenery, block.transform, false);
            next++;
        }
    }
}
