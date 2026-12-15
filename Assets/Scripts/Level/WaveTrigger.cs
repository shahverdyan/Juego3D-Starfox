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
    public const float SentrySole = -1.82f; // sole of the turret below its own origin
    const float DeckHalfLength = 5f, DeckHalfWidth = 4.5f, SentryHalfLength = 0.85f;

    [Tooltip("Floor for a Sentry with no road below. It appears with the turret: seen earlier, it would give it away.")]
    [SerializeField] GameObject sentryPad;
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
            if (sentryPad && slot.prefab.TryGetComponent(out EnemyBehaviour kind) && kind.Kind == EnemyBehaviour.Mode.Sentry)
                at = Ground(at);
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

    // A Sentry goes down to the road if the scenery has one there. Otherwise it keeps its height and brings its pad,
    // which belongs to the block and so outlives the turret.
    Vector3 Ground(Vector3 at)
    {
        var block = GetComponentInParent<LevelBlock>();
        bool front = false, back = false;
        float surface = 0f;
        if (block)
            foreach (Transform piece in block.GetComponentsInChildren<Transform>())
            {
                // A's road is made of pieces 10 u long named "Deck NNN", with the surface at their pivot.
                if (!piece.name.StartsWith("Deck")) continue;
                Vector3 deck = piece.position;
                if (Mathf.Abs(at.x - deck.x) > DeckHalfWidth) continue;
                bool underFront = Mathf.Abs(at.z - SentryHalfLength - deck.z) <= DeckHalfLength;
                bool underBack = Mathf.Abs(at.z + SentryHalfLength - deck.z) <= DeckHalfLength;
                if (underFront || underBack) surface = deck.y;
                front |= underFront;
                back |= underBack;
            }
        if (front && back) return new Vector3(at.x, surface - SentrySole, at.z);
        Instantiate(sentryPad, at + Vector3.up * SentrySole, Quaternion.identity, transform);
        return at;
    }

    void Update()
    {
        if (!player || player.Destroyed || Current != State.Waiting) return;
        State next = Evaluate(transform.position.z, player.transform.position.z, spawnDistance, minAhead);
        if (next == State.Fired) Spawn();
        else Current = next;
    }
}
