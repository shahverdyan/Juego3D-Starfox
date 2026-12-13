using UnityEngine;

// Lives on each spawned enemy (not on its block, which A may destroy first). Same rule as CombatWave: once the
// ship has passed it, the enemy shrinks and is removed 2 u behind. A miss never awards a kill or a prize.
public class PassCleanup : MonoBehaviour
{
    Transform player;

    public void Track(Transform ship) => player = ship;

    public static bool ShouldDestroy(float behind) => behind > 2f;

    void Update()
    {
        if (!player) return;
        float behind = player.position.z - transform.position.z;
        if (ShouldDestroy(behind)) Destroy(gameObject);
        else if (behind > 0f) transform.localScale *= Mathf.Exp(-20f * Time.deltaTime);
    }
}
