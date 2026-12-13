using UnityEngine;

// Added at spawn time by a WaveTrigger slot that carries a prize. When the enemy dies the prize appears ahead of
// the ship and inside the flight box, under the run's temporary root. Deterministic: no random chance.
public class EnemyDrop : MonoBehaviour
{
    const float MaxX = 3.4f, MaxY = 2.1f, MinAhead = 8f;

    EnemyHealth enemy;
    Pickup prefab;
    Transform parent, player;
    bool spawned;

    public static EnemyDrop Attach(EnemyHealth enemy, Pickup prefab, Transform parent, Transform player)
    {
        var drop = enemy.gameObject.AddComponent<EnemyDrop>();
        drop.enemy = enemy;
        drop.prefab = prefab;
        drop.parent = parent;
        drop.player = player;
        enemy.Died += drop.OnDied;
        return drop;
    }

    public static Vector3 DropPosition(Vector3 enemy, float playerZ) => new Vector3(
        Mathf.Clamp(enemy.x, -MaxX, MaxX), Mathf.Clamp(enemy.y, -MaxY, MaxY), Mathf.Max(enemy.z, playerZ + MinAhead));

    public Pickup Spawn()
    {
        if (spawned || !prefab) return null;
        spawned = true;
        Vector3 at = DropPosition(transform.position, player ? player.position.z : float.NegativeInfinity);
        Pickup item = Instantiate(prefab, at, prefab.transform.rotation, parent);
        item.Track(player);
        return item;
    }

    void OnDied() => Spawn();

    void OnDestroy()
    {
        if (enemy) enemy.Died -= OnDied;
    }
}
