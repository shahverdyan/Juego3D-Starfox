using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Read the ray after ShipAim has projected the pointer from the final camera pose.
[DefaultExecutionOrder(110)]
[RequireComponent(typeof(ShipAim), typeof(PlayerHealth), typeof(AudioSource))]
public class PlayerWeapons : MonoBehaviour, ILaserReceiver, IBombReceiver
{
    [Header("Targeting")]
    [SerializeField] InputActionAsset controls;
    [SerializeField] Transform muzzle;
    [SerializeField] LayerMask hitLayers;

    [Header("Laser")]
    [SerializeField, Min(0.1f)] float shotsPerSecond = 8f;
    [SerializeField, Min(1)] int laserDamage = 10;
    [SerializeField, Min(1f)] float laserRange = 65f;
    [SerializeField] LineRenderer trace;
    [SerializeField] LineRenderer secondTrace;
    [SerializeField, Min(0.01f)] float muzzleSpacing = 0.36f;
    [SerializeField, Min(0.01f)] float traceDuration = 0.075f;
    [SerializeField] ParticleSystem impactEffect;
    [SerializeField] ContactPulse contactPulse;
    [SerializeField] AudioClip laserSound;

    [Header("Bombs")]
    [SerializeField] Bomb bombPrefab;
    [SerializeField, Min(0)] int startingBombs = 3;
    [SerializeField, Min(1)] int maxBombs = 5;
    [SerializeField, Min(0f)] float bombCooldown = 0.4f;
    [SerializeField] Text bombCounter;
    [SerializeField] AudioClip launchSound;
    [SerializeField] AudioClip emptySound;

    public int Bombs { get; private set; }
    public int LaserLevel { get; private set; } = 1;
    public Transform TempRoot { get; set; }

    InputAction attack;
    ShipAim aim;
    ShipVisuals visuals;
    PlayerHealth health;
    AudioSource sounds;
    float nextShot, nextBomb, traceUntil, emptyUntil;
    BeamEnd leftEnd, rightEnd;
    bool waitForRelease;
    bool hitEnemy, hitSurface;
    readonly Collider[] muzzleOverlap = new Collider[1];
    readonly RaycastHit[] nearby = new RaycastHit[8];

    // Physics returns a contact on the simulation pose. Draw that same contact on the
    // interpolated pose for the lifetime of the flash, even as the muzzle moves.
    struct BeamEnd
    {
        readonly Transform target;
        readonly Vector3 offset;
        Vector3 point;

        public BeamEnd(Vector3 impact, Rigidbody body)
        {
            point = impact;
            target = body ? body.transform : null;
            offset = body ? Quaternion.Inverse(body.rotation) * (impact - body.position) : Vector3.zero;
        }

        public Vector3 Position()
        {
            // A destroyed enemy leaves the last visible contact in place.
            if (target && target.gameObject.activeInHierarchy)
                point = target.position + target.rotation * offset;
            return point;
        }
    }

    void Awake()
    {
        aim = GetComponent<ShipAim>();
        visuals = GetComponent<ShipVisuals>();
        health = GetComponent<PlayerHealth>();
        sounds = GetComponent<AudioSource>();
        attack = controls.FindAction("Player/Attack", true);
        // The two standalone labs still use the original single-beam scene.
        if (!secondTrace) secondTrace = Instantiate(trace, trace.transform.parent);
        ResetLoadout();
    }

    public void ResetLoadout()
    {
        ClearLaser();
        nextShot = nextBomb = 0f;
        Bombs = Mathf.Clamp(startingBombs, 0, maxBombs);
        UpdateCounter();
    }

    public bool UpgradeLaser()
    {
        if (health.Destroyed || LaserLevel == 2) return false;
        LaserLevel = 2;
        return true;
    }

    void ClearLaser()
    {
        LaserLevel = 1;
        leftEnd = rightEnd = default;
        trace.enabled = secondTrace.enabled = false;
    }

    void OnEnable()
    {
        health.Died += ClearLaser;
        attack.Enable();
        waitForRelease = attack.IsPressed() || Mouse.current?.leftButton.isPressed == true;
    }

    void OnDisable()
    {
        health.Died -= ClearLaser;
        attack.Disable();
        trace.enabled = secondTrace.enabled = false;
    }

    void LateUpdate()
    {
        if (trace.enabled)
        {
            float fade = Mathf.Clamp01((traceUntil - Time.time) / traceDuration);
            DrawBeams(fade, secondTrace.enabled);
        }

        if (emptyUntil > 0f && Time.time >= emptyUntil) UpdateCounter();
        if (health.Destroyed || !aim.isActiveAndEnabled || Time.timeScale == 0f) return;
        if (waitForRelease)
        {
            if (attack.IsPressed() || Mouse.current?.leftButton.isPressed == true) return;
            waitForRelease = false;
        }

        if (Time.time >= nextShot && (attack.IsPressed() || attack.WasPressedThisFrame()))
            FireLaser();
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            TryLaunchBomb();
    }

    Vector3 ShotDirection(float range, Vector3? laserOffset = null)
    {
        // Start on the ship's depth plane so passed obstacles behind the ship cannot steal the aim.
        Ray ray = aim.AimRay;
        float start = (muzzle.position.z - ray.origin.z) / ray.direction.z;
        var sight = new Ray(ray.GetPoint(start), ray.direction);
        Vector3 background = aim.AimPoint;
        bool hit = Physics.Raycast(sight, out RaycastHit visible, range, hitLayers, QueryTriggerInteraction.Collide);
        if (!hit && laserOffset.HasValue) hit = TryRenderedScout(sight, range, ref background, out visible);
        if (!hit) return (background - muzzle.position).normalized;

        Vector3 point = visible.point;
        if (laserOffset.HasValue && visible.collider is BoxCollider box &&
            box.TryGetComponent<EnemyBehaviour>(out var enemy) && enemy.Kind == EnemyBehaviour.Mode.Scout)
            point = FitScoutAim(box, point, laserOffset.Value);
        return (point - muzzle.position).normalized;
    }

    // On a miss, look for a Scout whose interpolated wing is still under the pointer.
    // The sweep only collects candidates. The exact ray must hit the rendered box.
    bool TryRenderedScout(Ray sight, float range, ref Vector3 background, out RaycastHit nearest)
    {
        nearest = default;
        float closest = range;
        int count = Physics.SphereCastNonAlloc(sight, .3f, nearby, range,
            hitLayers.value & (1 << Layers.Enemy), QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            var candidate = nearby[i];
            var body = candidate.rigidbody;
            if (!body || body.interpolation == RigidbodyInterpolation.None ||
                !candidate.collider.TryGetComponent<EnemyBehaviour>(out var enemy) ||
                enemy.Kind != EnemyBehaviour.Mode.Scout) continue;

            var model = body.transform;
            // For a near miss, cross the pointer ray at the wing's depth. Using the
            // distant aim plane here would fire below the pointer due to parallax.
            float depth = Vector3.Dot(model.position - sight.origin, sight.direction);
            if (depth > 0f && depth < closest)
            {
                closest = depth;
                background = sight.GetPoint(depth);
            }
            Quaternion toPhysics = body.rotation * Quaternion.Inverse(model.rotation);
            var ray = new Ray(body.position + toPhysics * (sight.origin - model.position),
                toPhysics * sight.direction);
            if (!candidate.collider.Raycast(ray, out var hit, range)) continue;
            nearest = hit;
            range = hit.distance;
        }
        return nearest.collider;
    }

    // Only adjust a confirmed Scout hit. Keep the parallel pair inside the banked
    // hitbox by shifting the common aim just enough at a wing tip.
    public static Vector3 FitScoutAim(BoxCollider box, Vector3 point, Vector3 halfSpacing)
    {
        var body = box.attachedRigidbody;
        Quaternion rotation = body ? body.rotation : box.transform.rotation;
        Vector3 centre = box.bounds.center;
        Quaternion inverse = Quaternion.Inverse(rotation);
        Vector3 local = inverse * (point - centre);
        Vector3 separation = inverse * halfSpacing;
        Vector3 halfSize = Vector3.Scale(box.size, box.transform.lossyScale) * .5f;
        for (int i = 0; i < 3; i++)
        {
            float margin = Mathf.Max(0f, Mathf.Abs(halfSize[i]) - Mathf.Abs(separation[i]) - .005f);
            local[i] = Mathf.Clamp(local[i], -margin, margin);
        }
        return centre + rotation * local;
    }

    void FireLaser()
    {
        nextShot = Time.time + 1f / shotsPerSecond;
        // Aim once from the centre. Both emitters share a direction, never a hit result.
        bool twin = LaserLevel == 2;
        hitEnemy = hitSurface = false;
        Vector3 offset = twin ? muzzle.right * (muzzleSpacing * 0.5f) : Vector3.zero;
        Vector3 direction = ShotDirection(laserRange, offset);
        leftEnd = CastBeam(muzzle.position - offset, direction);
        if (twin) rightEnd = CastBeam(muzzle.position + offset, direction);
        DrawBeams(1f, twin);
        aim.ConfirmShot(hitEnemy, hitSurface);
        if (visuals) visuals.Kick(twin ? 0.06f : 0.04f);
        traceUntil = Time.time + traceDuration;
        sounds.PlayOneShot(laserSound, 0.72f);
    }

    void DrawBeams(float fade, bool twin)
    {
        Vector3 offset = twin ? muzzle.right * (muzzleSpacing * 0.5f) : Vector3.zero;
        Draw(trace, muzzle.position - offset, leftEnd.Position(), fade);
        if (twin) Draw(secondTrace, muzzle.position + offset, rightEnd.Position(), fade);
    }

    static void Draw(LineRenderer beam, Vector3 start, Vector3 end, float fade)
    {
        beam.enabled = fade > 0f;
        beam.widthMultiplier = fade;
        beam.SetPosition(0, start);
        beam.SetPosition(1, end);
    }

    BeamEnd CastBeam(Vector3 origin, Vector3 direction)
    {
        Vector3 end = origin + direction * laserRange;
        Collider obstacle = null;
        if (Physics.OverlapSphereNonAlloc(origin, 0.015f, muzzleOverlap, hitLayers, QueryTriggerInteraction.Collide) > 0)
        {
            obstacle = muzzleOverlap[0];
            end = origin;
        }
        else if (Physics.Raycast(origin, direction, out RaycastHit hit, laserRange, hitLayers, QueryTriggerInteraction.Collide))
        {
            obstacle = hit.collider;
            end = hit.point;
        }

        var endpoint = new BeamEnd(end, obstacle ? obstacle.attachedRigidbody : null);
        if (obstacle)
        {
            hitSurface = true;
            EnemyHealth enemy = obstacle.GetComponentInParent<EnemyHealth>();
            bool shattered = !enemy && obstacle.TryGetComponent<RockHazard>(out var rock) && rock.LaserHit(TempRoot);
            bool plate = enemy && enemy.TryGetComponent<ArmorPlate>(out _);
            if (enemy && enemy.TakeDamage(laserDamage, end) && !plate) hitEnemy = true;

            // Warden already has its own sound and sparks for both armour and core.
            if (!enemy || (!plate && !enemy.TryGetComponent<ImpactFeedback>(out _)))
                Instantiate(impactEffect, end, Quaternion.identity, TempRoot);
            if (!enemy && contactPulse)
                contactPulse.Emit(end - direction * 0.04f, new Color(1f, 0.62f, 0.16f), shattered ? 1.65f : 0.52f, TempRoot);
        }
        return endpoint;
    }

    void TryLaunchBomb()
    {
        if (Bombs == 0)
        {
            emptyUntil = Time.time + 0.55f;
            bombCounter.text = "SIN CARGA";
            bombCounter.color = new Color(1f, 0.38f, 0.15f);
            sounds.PlayOneShot(emptySound);
            return;
        }
        if (Time.time < nextBomb) return;

        nextBomb = Time.time + bombCooldown;
        Bombs--;
        UpdateCounter();
        Quaternion heading = Quaternion.LookRotation(ShotDirection(bombPrefab.Range));
        Bomb bomb = Instantiate(bombPrefab, muzzle.position, heading, TempRoot);
        bomb.Launch(hitLayers, contactPulse);
        aim.ConfirmShot(false, false, true);
        if (visuals) visuals.Kick(0.13f);
        sounds.PlayOneShot(launchSound);
    }

    public bool AddBomb()
    {
        if (Bombs >= maxBombs || health.Destroyed) return false;
        Bombs++;
        UpdateCounter();
        return true;
    }

    void UpdateCounter()
    {
        emptyUntil = 0f;
        bombCounter.text = $"BOMBAS    {Bombs} / {maxBombs}";
        bombCounter.color = new Color(0.85f, 0.76f, 1f);
    }
}
