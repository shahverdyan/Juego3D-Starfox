using System;
using System.Collections.Generic;
using UnityEngine;

// One wave of a level block, placed at the local Z where its enemies appear. Fires once when the ship comes
// within spawnDistance (same rule as CombatWave). A wave already too close (a rebuild with an earlier block still
// loaded) is discarded instead of popping up in the ship's face. Enemies go under the run's temporary root.
public class WaveTrigger : MonoBehaviour
{
    [Serializable]
    public struct Slot
    {
        public EnemyHealth prefab;
        public Vector2 position;
        public Pickup drop;
        [Tooltip("Scout only: height gained (or lost) while it flies. 0 is a level crossing.")]
        public float climb;
        [Tooltip("Scout only: stays on its side, so with a climb it flies straight up or down.")]
        public bool holdSide;
    }

    public enum State { Waiting, Fired, Discarded }

    [SerializeField] Slot[] slots = new Slot[0];
    [SerializeField, Min(1f)] float spawnDistance = 29f;
    [SerializeField, Min(0f)] float minAhead = 6f;

    PlayerHealth player;
    Transform tempRoot;
    bool mirror;

    public State Current { get; private set; }
    public bool Armed => player;
    public IReadOnlyList<Slot> Slots => slots;

    public static State Evaluate(float triggerZ, float playerZ, float spawnDistance, float minAhead)
    {
        float ahead = triggerZ - playerZ;
        if (ahead > spawnDistance) return State.Waiting;
        return ahead >= minAhead ? State.Fired : State.Discarded;
    }

    public void Arm(PlayerHealth ship, Transform root, bool mirrored)
    {
        player = ship;
        tempRoot = root;
        mirror = mirrored;
        Current = State.Waiting;
    }

    public IReadOnlyList<EnemyHealth> Spawn()
    {
        Current = State.Fired;
        var enemies = new List<EnemyHealth>(slots.Length);
        float z = transform.position.z;
        foreach (Slot slot in slots)
        {
            if (!slot.prefab) continue;
            var at = new Vector3(mirror ? -slot.position.x : slot.position.x, slot.position.y, z);
            EnemyHealth enemy = Instantiate(slot.prefab, at, slot.prefab.transform.rotation, tempRoot);
            if (enemy.TryGetComponent(out EnemyBehaviour behaviour))
            {
                behaviour.SetPath(slot.climb, slot.holdSide);
                behaviour.SetShotParent(tempRoot);
            }
            if (enemy.TryGetComponent(out IEnemyTargetReceiver receiver)) receiver.SetTarget(player.transform);
            enemy.gameObject.AddComponent<PassCleanup>().Track(player.transform);
            if (slot.drop) EnemyDrop.Attach(enemy, slot.drop, tempRoot, player.transform);
            enemies.Add(enemy);
        }
        return enemies;
    }

    void Update()
    {
        if (!player || player.Destroyed || Current != State.Waiting) return;
        State next = Evaluate(transform.position.z, player.transform.position.z, spawnDistance, minAhead);
        if (next == State.Fired) Spawn();
        else Current = next;
    }
}
