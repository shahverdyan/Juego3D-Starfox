using UnityEngine;

public class TileCreator : MonoBehaviour
{
    [SerializeField] GameObject[] tiles;
    [SerializeField] Transform player;
    [SerializeField, Min(10f)] float previewDistance = 120f;

    const float TileLength = 10f;
    float nextZ = 15f;

    void Start() => FillAhead();
    void FixedUpdate() => FillAhead();

    void FillAhead()
    {
        while (transform.position.z + nextZ < player.position.z + previewDistance)
        {
            GameObject prefab = tiles[Random.Range(0, tiles.Length)];
            GameObject tile = Instantiate(prefab, transform.position + Vector3.forward * nextZ,
                transform.rotation, transform);
            foreach (var rock in tile.GetComponentsInChildren<RockHazard>())
                rock.Track(player);
            nextZ += TileLength;
        }
    }
}
