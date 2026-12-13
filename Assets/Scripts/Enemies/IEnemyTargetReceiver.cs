using UnityEngine;

// Optional hook for enemy behaviours: a wave hands them the player after Awake and before Start.
public interface IEnemyTargetReceiver
{
    void SetTarget(Transform player);
}
