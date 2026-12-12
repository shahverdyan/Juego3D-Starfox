using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Read the ray after ShipAim has projected the pointer from the final camera pose.
[DefaultExecutionOrder(110)]
[RequireComponent(typeof(ShipAim), typeof(PlayerHealth), typeof(AudioSource))]
public class PlayerWeapons : MonoBehaviour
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
    [SerializeField, Min(0.01f)] float traceDuration = 0.075f;
    [SerializeField] ParticleSystem impactEffect;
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

    InputAction attack;
    ShipAim aim;
    PlayerHealth health;
    AudioSource sounds;
    float nextShot, nextBomb, traceUntil, emptyUntil;
    readonly Collider[] muzzleOverlap = new Collider[1];

    void Awake()
    {
        aim = GetComponent<ShipAim>();
        health = GetComponent<PlayerHealth>();
        sounds = GetComponent<AudioSource>();
        attack = controls.FindAction("Player/Attack", true);
        Bombs = Mathf.Clamp(startingBombs, 0, maxBombs);
        UpdateCounter();
    }

    void OnEnable() => attack.Enable();

    void OnDisable()
    {
        attack.Disable();
        trace.enabled = false;
    }

    void LateUpdate()
    {
        if (trace.enabled)
        {
            float fade = Mathf.Clamp01((traceUntil - Time.time) / traceDuration);
            trace.enabled = fade > 0f && !health.Destroyed;
            trace.widthMultiplier = fade;
            trace.SetPosition(0, muzzle.position);
        }

        if (emptyUntil > 0f && Time.time >= emptyUntil) UpdateCounter();
        if (health.Destroyed || !aim.isActiveAndEnabled || Time.timeScale == 0f) return;

        if (Time.time >= nextShot && (attack.IsPressed() || attack.WasPressedThisFrame()))
            FireLaser();
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            TryLaunchBomb();
    }

    Vector3 ShotDirection(float range)
    {
        // Start on the ship's depth plane so passed obstacles behind the ship cannot steal the aim.
        Ray ray = aim.AimRay;
        float start = (muzzle.position.z - ray.origin.z) / ray.direction.z;
        Vector3 point = Physics.Raycast(ray.GetPoint(start), ray.direction, out RaycastHit visible,
            range, hitLayers, QueryTriggerInteraction.Collide) ? visible.point : aim.AimPoint;
        return (point - muzzle.position).normalized;
    }

    void FireLaser()
    {
        nextShot = Time.time + 1f / shotsPerSecond;
        Vector3 origin = muzzle.position;
        Vector3 direction = ShotDirection(laserRange);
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

        if (obstacle)
        {
            obstacle.GetComponentInParent<EnemyHealth>()?.TakeDamage(laserDamage, end);
            Instantiate(impactEffect, end, Quaternion.identity);
        }
        trace.SetPosition(0, origin);
        trace.SetPosition(1, end);
        trace.widthMultiplier = 1f;
        trace.enabled = true;
        traceUntil = Time.time + traceDuration;
        sounds.PlayOneShot(laserSound);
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
        Bomb bomb = Instantiate(bombPrefab, muzzle.position, heading);
        bomb.Launch(hitLayers);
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
