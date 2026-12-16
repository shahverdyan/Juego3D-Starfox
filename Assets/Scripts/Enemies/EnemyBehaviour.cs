using UnityEngine;

// Three enemy patterns sharing one cycle: read the player, warn (eye + tone), attack, recover.
// Scout weaves and fires once, Charger follows then rams, Sentry stays anchored and fires bursts.
// The player arrives through IEnemyTargetReceiver (CombatWave today, F3 waves later). Without a living
// target nothing attacks. Death always goes through EnemyHealth, so F3 drops can listen to Died.
[RequireComponent(typeof(EnemyHealth), typeof(Rigidbody))]
public class EnemyBehaviour : MonoBehaviour, IEnemyTargetReceiver
{
    public enum Mode { Scout, Charger, Sentry }

    [SerializeField] Mode mode;

    [Header("Shared")]
    [SerializeField] EnemyTelegraph telegraph;
    [SerializeField] Transform[] muzzles;
    [SerializeField] EnemyShot shotPrefab;
    [Tooltip("Optional root for temporary objects, so a later reset can clear shots in one place.")]
    [SerializeField] Transform shotParent;
    [SerializeField] AudioClip shotClip;
    [SerializeField, Min(0)] int contactDamage = 20;
    [Tooltip("Spark and clang when the enemy rams or touches the ship (separate from the hit answer on the root).")]
    [SerializeField] ImpactFeedback contactFeedback;
    [SerializeField, Min(0.01f)] float approachSmoothing = 0.5f;

    [Header("Scout")]
    [SerializeField, Min(1f)] float scoutHold = 18f;
    public const float DefaultCrossWidth = 3.5f;
    public const float ScoutLegs = 1.5f; // One crossing and half the return before losing the lead.
    [SerializeField, Min(0.5f)] float crossWidth = DefaultCrossWidth;
    [Tooltip("Seconds holding the lead. The Scout keeps weaving while the ship passes it.")]
    [SerializeField, Min(0.5f)] float crossTime = 3f;
    [SerializeField, Range(0f, 1f)] float scoutWarnAt = 0.3f;
    [SerializeField, Range(0f, 1f)] float scoutFireAt = 0.5f;
    [SerializeField, Min(1f)] float scoutShotSpeed = 26f;
    [SerializeField, Min(1)] int scoutShotDamage = 15;
    [SerializeField, Range(0f, 60f)] float scoutBank = 25f;

    [Header("Charger")]
    [SerializeField, Min(1f)] float chargerHold = 16f;
    [SerializeField, Min(0.01f)] float followSmoothing = 0.6f;
    [SerializeField, Min(0f)] float followTime = 1.5f;
    [SerializeField, Min(0.1f)] float chargerWarn = 0.8f;
    [SerializeField, Min(1f)] float chargeSpeed = 18f;

    [Header("Sentry")]
    [SerializeField] Transform head;
    [SerializeField, Range(0f, 90f)] float maxTurn = 60f;
    [SerializeField, Min(1f)] float turnSpeed = 180f;
    [SerializeField, Min(0f)] float firstDelay = 0.15f;
    [SerializeField, Min(0.1f)] float sentryWarn = 0.7f;
    [SerializeField, Min(1)] int burstCount = 3;
    [SerializeField, Min(0.02f)] float burstGap = 0.18f;
    [SerializeField, Min(0f)] float sentryCooldown = 1.6f;
    [SerializeField, Min(1f)] float sentryShotSpeed = 24f;
    [SerializeField, Min(1)] int sentryShotDamage = 10;
    [SerializeField, Min(0f)] float minFireDistance = 6f;

    enum Phase { Ready, Warning, Attacking }

    Transform target;
    Rigidbody targetBody;
    PlayerHealth targetHealth;
    Rigidbody body;
    AudioSource voice;

    Phase phase;
    float timer, offsetZ, offsetVelocity, crossProgress, lastTargetZ;
    Vector2 scoutStart;
    float climb;
    bool holdSide;
    Vector2 followVelocity;
    Vector3 chargeVelocity;
    int shotsLeft, nextMuzzle;
    bool contactDone, warned, fired;

    public Mode Kind => mode;

    public static float CrossEndX(float startX, float crossWidth) =>
        Mathf.Abs(startX) < 0.1f ? crossWidth : -Mathf.Sign(startX) * crossWidth;

    // Narrow paths in tunnels weave within the assigned lane instead of crossing the walls.
    static float TurnX(float startX, bool holdSide, float width) =>
        holdSide ? startX - Mathf.Sign(startX) * 0.75f : CrossEndX(startX, width);

    // Progress counts legs. Reverse the whole curve so diagonal pairs stay separated on return.
    public static Vector2 ScoutPosition(Vector2 start, float climb, bool holdSide, float crossWidth, float progress)
    {
        float k = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(progress, 1f));
        float endX = TurnX(start.x, holdSide, crossWidth);
        return new Vector2(Mathf.Lerp(start.x, endX, k), start.y + climb * k);
    }

    public static Vector3 ChargeDirection(Vector3 from, Vector2 lockedXY, float hold) =>
        (new Vector3(lockedXY.x, lockedXY.y, from.z - hold) - from).normalized;

    // True if the ship is still beyond minDistance when the last shot of the burst leaves.
    public static bool SentryCanStartBurst(float gap, float playerSpeedZ, float warn, int count, float burstGap, float minDistance) =>
        gap - Mathf.Max(0f, playerSpeedZ) * (warn + Mathf.Max(0, count - 1) * burstGap) > minDistance;

    public void SetTarget(Transform player)
    {
        target = player;
        targetBody = player ? player.GetComponent<Rigidbody>() : null;
        targetHealth = player ? player.GetComponent<PlayerHealth>() : null;
        if (!player) return;

        lastTargetZ = TargetPosition.z;
        offsetZ = transform.position.z - lastTargetZ;
        scoutStart = transform.position;
        timer = mode == Mode.Sentry ? firstDelay : followTime;
    }

    // Scout only: height gained or lost during the manoeuvre, and whether it stays on its own side.
    public void SetPath(float climb, bool holdSide)
    {
        this.climb = climb;
        this.holdSide = holdSide;
    }

    // F3: blocks route shots under the run's temporary root so a rebuild clears them.
    public void SetShotParent(Transform parent) => shotParent = parent;

    public bool CanAttack() => target && targetHealth && !targetHealth.Destroyed;

    Vector3 TargetPosition => targetBody ? targetBody.position : target.position;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        voice = GetComponent<AudioSource>();
    }

    void FixedUpdate()
    {
        if (!target) return;
        float dt = Time.fixedDeltaTime;
        if (!CanAttack() && phase == Phase.Warning) CancelWarning();

        switch (mode)
        {
            case Mode.Scout: TickScout(dt); break;
            case Mode.Charger: TickCharger(dt); break;
            case Mode.Sentry: TickSentry(dt); break;
        }
        lastTargetZ = TargetPosition.z;
    }

    // Keeps a fixed lead over the ship, easing in from the spawn distance.
    float HoldZ(float hold, float dt)
    {
        offsetZ = Mathf.SmoothDamp(offsetZ, hold, ref offsetVelocity, approachSmoothing, Mathf.Infinity, dt);
        return TargetPosition.z + offsetZ;
    }

    void TickScout(float dt)
    {
        crossProgress += dt / crossTime;
        float leg = crossProgress * ScoutLegs;
        Vector2 at = ScoutPosition(scoutStart, climb, holdSide, crossWidth, leg);
        float z = crossProgress <= 1f ? HoldZ(scoutHold, dt) : body.position.z;
        body.MovePosition(new Vector3(at.x, at.y, z));
        float span = TurnX(scoutStart.x, holdSide, crossWidth) - scoutStart.x;
        float bank = Mathf.Clamp(span / crossWidth, -1f, 1f) * scoutBank * Mathf.Sin(leg * Mathf.PI);
        body.MoveRotation(Quaternion.Euler(0f, 0f, bank));

        if (!warned && crossProgress >= scoutWarnAt && CanAttack())
        {
            warned = true;
            phase = Phase.Warning;
            if (telegraph) telegraph.Warn((scoutFireAt - scoutWarnAt) * crossTime);
        }
        if (warned && !fired && phase == Phase.Warning && crossProgress >= scoutFireAt)
        {
            fired = true;
            phase = Phase.Attacking;
            if (CanAttack()) FireAt(TargetPosition, scoutShotSpeed, scoutShotDamage);
        }
    }

    void TickCharger(float dt)
    {
        if (phase == Phase.Attacking)
        {
            body.MovePosition(body.position + chargeVelocity * dt);
            return;
        }

        // Follow with delay until the warning ends, then lock the ship's current X/Y.
        Vector3 player = TargetPosition;
        Vector2 xy = Vector2.SmoothDamp(new Vector2(body.position.x, body.position.y),
            new Vector2(player.x, player.y), ref followVelocity, followSmoothing, Mathf.Infinity, dt);
        body.MovePosition(new Vector3(xy.x, xy.y, HoldZ(chargerHold, dt)));

        timer -= dt;
        if (phase == Phase.Ready && timer <= 0f && CanAttack())
        {
            phase = Phase.Warning;
            timer = chargerWarn;
            if (telegraph) telegraph.Warn(chargerWarn);
        }
        else if (phase == Phase.Warning && timer <= 0f)
        {
            BeginCharge(new Vector2(player.x, player.y), (player.z - lastTargetZ) / dt);
        }
    }

    void BeginCharge(Vector2 locked, float playerSpeedZ)
    {
        phase = Phase.Attacking;
        // Reach the locked X/Y as the gap closes, so it's dodgeable by moving after the lock.
        float gap = Mathf.Max(1f, body.position.z - TargetPosition.z);
        float meetTime = gap / (chargeSpeed + Mathf.Max(0f, playerSpeedZ));
        Vector3 direction = ChargeDirection(body.position, locked, chargeSpeed * meetTime);
        float length = new Vector3(locked.x - body.position.x, locked.y - body.position.y, chargeSpeed * meetTime).magnitude;
        chargeVelocity = direction * (length / meetTime);
        body.MoveRotation(Quaternion.LookRotation(-direction));
    }

    void TickSentry(float dt)
    {
        Vector3 player = TargetPosition;
        if (head) AimHead(player, dt);

        timer -= dt;
        switch (phase)
        {
            case Phase.Ready:
                if (timer <= 0f && CanAttack() && SentryCanStartBurst(transform.position.z - player.z,
                        (player.z - lastTargetZ) / dt, sentryWarn, burstCount, burstGap, minFireDistance))
                {
                    phase = Phase.Warning;
                    timer = sentryWarn;
                    if (telegraph) telegraph.Warn(sentryWarn);
                }
                break;
            case Phase.Warning:
                if (timer <= 0f)
                {
                    phase = Phase.Attacking;
                    shotsLeft = burstCount;
                    timer = 0f;
                }
                break;
            case Phase.Attacking:
                if (timer > 0f) break;
                // Never fire from point-blank or from behind the ship: cut the burst short instead.
                bool inRange = transform.position.z - player.z > minFireDistance;
                if (CanAttack() && inRange) FireAt(player, sentryShotSpeed, sentryShotDamage);
                timer = burstGap;
                if (--shotsLeft <= 0 || !inRange)
                {
                    phase = Phase.Ready;
                    timer = sentryCooldown;
                }
                break;
        }
    }

    void AimHead(Vector3 player, float dt)
    {
        // The model's nose points along local -Z.
        Vector3 local = transform.InverseTransformDirection(head.position - player);
        if (local.sqrMagnitude < 1e-4f) return;
        Quaternion desired = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(local), maxTurn);
        head.localRotation = Quaternion.RotateTowards(head.localRotation, desired, turnSpeed * dt);
    }

    void CancelWarning()
    {
        if (telegraph) telegraph.Stop();
        phase = Phase.Ready;
        timer = mode == Mode.Sentry ? sentryCooldown : followTime;
    }

    void FireAt(Vector3 point, float speed, int damage)
    {
        if (!shotPrefab || muzzles == null || muzzles.Length == 0) return;
        Transform muzzle = muzzles[nextMuzzle++ % muzzles.Length];
        Vector3 direction = (point - muzzle.position).normalized;
        EnemyShot shot = Instantiate(shotPrefab, muzzle.position, Quaternion.LookRotation(direction), shotParent);
        shot.Launch(direction, speed, damage);
        voice.PlayVaried(shotClip, 0.95f, 1.05f);
    }

    // One damaging contact per enemy. Returns whether this contact did damage.
    public bool Contact(Rigidbody body)
    {
        if (contactDone || contactDamage <= 0 || !body || !body.TryGetComponent(out PlayerHealth player)) return false;
        Collider own = GetComponent<Collider>();
        Vector3 contact = own ? own.ClosestPoint(body.position) : body.position;
        contactDone = player.TakeDamage(contactDamage, contact);
        if (contactDone && contactFeedback) contactFeedback.Play(contact);
        return contactDone;
    }

    void OnTriggerEnter(Collider other) => Contact(other.attachedRigidbody);
}
