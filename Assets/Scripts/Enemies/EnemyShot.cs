using UnityEngine;

// Enemy projectile. Sweeps its own path each physics step so fast shots cannot skip through the ship.
// Independent of whoever fired it (the boss in F4 can reuse it), and has no collider of its own so the
// player's laser never intercepts it.
public class EnemyShot : MonoBehaviour
{
    [SerializeField, Min(0.01f)] float radius = 0.25f;
    [SerializeField, Min(0.1f)] float lifetime = 3f;
    [Tooltip("Player (6) and Hazard (7): rocks block shots, other enemies do not.")]
    [SerializeField] LayerMask hitLayers = Layers.Mask(Layers.Player, Layers.Hazard);
    [SerializeField] ParticleSystem impactEffect;
    [SerializeField] AudioClip impactSound;
    [SerializeField, Min(0.01f)] float fadeTime = 0.15f;

    static readonly Collider[] overlap = new Collider[4];
    Vector3 direction = Vector3.forward;
    float speed, age, fade;
    int damage;
    Collider hitCollider;
    Vector3 hitPoint, startScale;

    public bool Finished { get; private set; }

    public void Launch(Vector3 direction, float speed, int damage)
    {
        this.direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector3.forward;
        this.speed = speed;
        this.damage = damage;
        age = 0f;
        Finished = false;
        transform.rotation = Quaternion.LookRotation(this.direction);
    }

    // Advances the shot by dt. Returns the collider it reached this step, or null.
    public Collider Step(float dt)
    {
        if (Finished) return null;
        age += dt;
        Vector3 position = transform.position;

        // The ship can move into the shot between two sweeps.
        if (Physics.OverlapSphereNonAlloc(position, radius, overlap, hitLayers, QueryTriggerInteraction.Collide) > 0)
        {
            Finish(overlap[0], overlap[0].ClosestPoint(position));
            return hitCollider;
        }

        float distance = speed * dt;
        if (Physics.SphereCast(position, radius, direction, out RaycastHit hit, distance, hitLayers,
                QueryTriggerInteraction.Collide))
        {
            transform.position = position + direction * hit.distance;
            Finish(hit.collider, hit.point);
            return hitCollider;
        }

        transform.position = position + direction * distance;
        if (age >= lifetime) Finish(null, transform.position);
        return null;
    }

    void Finish(Collider target, Vector3 point)
    {
        Finished = true;
        hitCollider = target;
        hitPoint = point;
        startScale = transform.localScale;
    }

    void FixedUpdate()
    {
        if (Finished) return;
        Step(Time.fixedDeltaTime);
        if (Finished) Resolve();
    }

    void Resolve()
    {
        if (hitCollider && hitCollider.attachedRigidbody &&
            hitCollider.attachedRigidbody.TryGetComponent(out PlayerHealth player))
        {
            // Goes through PlayerHealth, so the barrel roll's protection also covers enemy fire.
            player.TakeDamage(damage, hitPoint);
        }

        if (impactEffect) Instantiate(impactEffect, hitPoint, Quaternion.identity);
        if (hitCollider) ImpactFeedback.PlayAt(impactSound, hitPoint, 0.8f);
    }

    void Update()
    {
        if (!Finished) return;
        // Shrink out instead of vanishing.
        fade += Time.deltaTime;
        transform.localScale = startScale * Mathf.Clamp01(1f - fade / fadeTime);
        if (fade >= fadeTime) Destroy(gameObject);
    }
}
