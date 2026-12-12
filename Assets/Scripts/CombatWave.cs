using UnityEngine;

// Optional hook for the behaviours on B's prefabs. Called after Awake and before Start.
public interface IEnemyTargetReceiver
{
    void SetTarget(Transform player);
}

public class CombatWave : MonoBehaviour
{
    [System.Serializable]
    struct Slot
    {
        public EnemyHealth prefab;
        public Vector2 position;
    }

    [SerializeField] PlayerHealth player;
    [SerializeField] Slot[] formation;
    [SerializeField, Min(1f)] float firstDistance = 19f;
    [SerializeField, Min(1f)] float spacing = 40f;
    [SerializeField, Min(1f)] float spawnDistance = 29f;
    float nextZ;

    void Start() => nextZ = player.transform.position.z + firstDistance;

    void Update()
    {
        if (player.Destroyed) return;
        float z = player.transform.position.z;
        if (nextZ <= z + spawnDistance)
        {
            foreach (Slot slot in formation)
            {
                if (!slot.prefab) continue;
                var position = new Vector3(slot.position.x, slot.position.y, nextZ);
                var enemy = Instantiate(slot.prefab, position, slot.prefab.transform.rotation, transform);
                enemy.GetComponent<IEnemyTargetReceiver>()?.SetTarget(player.transform);
            }
            nextZ += spacing;
        }

        // Clear passed targets before they occlude the chase camera. A miss never awards a kill.
        foreach (Transform enemy in transform)
        {
            float behind = z - enemy.position.z;
            if (behind > 2f) Destroy(enemy.gameObject);
            else if (behind > 0f) enemy.localScale *= Mathf.Exp(-20f * Time.deltaTime);
        }
    }
}
