using UnityEngine;

// Free-flying pieces of hot crust. Like EnemyShot, each sweeps its path instead
// of adding a new collider that would intercept the pilot's next laser.
public sealed class MeteorFragment : MonoBehaviour
{
    const float Lifetime = 2.45f;
    const int ShieldDamage = 12, EnemyDamage = 20;
    static readonly int Targets = Layers.Mask(Layers.Player, Layers.Enemy, Layers.Hazard);
    static readonly Collider[] Overlap = new Collider[1];

    // Three pieces fly back, two across the lane, three through the next formation.
    static readonly Vector3[] Spread =
    {
        new(-2.2f, .9f, -5f), new(1.7f, 1.4f, -4f), new(.12f, -.85f, -6.5f),
        new(-5f, -2f, 2f), new(5f, .6f, 3f),
        new(-1.6f, .42f, 21f), new(.08f, .05f, 23f), new(1.55f, -.4f, 20f)
    };

    Vector3 velocity, spin;
    float age, radius;
    public bool Finished { get; private set; }

    public static void Burst(Vector3 center, float rockRadius, Mesh mesh, Material material, Transform root)
    {
        // Use the same distribution after a retry, with a different roll for each meteor.
        Quaternion roll = Quaternion.AngleAxis(center.z * 67f, Vector3.forward);
        // Keep the dark side visible against space as the hot face turns away.
        var glow = new MaterialPropertyBlock();
        glow.SetColor("_EmissionColor", new Color(.46f, .16f, .045f));
        for (int i = 0; i < Spread.Length; i++)
        {
            Vector3 speed = roll * Spread[i];
            var piece = OrbitalObstacleMotion.Model(root, mesh, material);
            piece.GetComponent<MeshRenderer>().SetPropertyBlock(glow);
            piece.position = center + speed.normalized * (.42f * rockRadius);
            piece.rotation = roll * Quaternion.Euler(i * 35, i * 87, i * 53);
            piece.gameObject.AddComponent<MeteorFragment>().Launch(speed, rockRadius * (.21f + .045f * (i % 3)));
        }
    }

    public void Launch(Vector3 speed, float size)
    {
        velocity = speed;
        radius = size;
        transform.localScale = Vector3.one * size;
        spin = new Vector3(110 + speed.y * 40, speed.x * 54, 95);
    }

    void FixedUpdate()
    {
        Step(Time.fixedDeltaTime);
        if (Finished) Destroy(gameObject);
    }

    public void Step(float dt)
    {
        if (Finished) return;
        dt = Mathf.Min(dt, Lifetime - age);
        age += dt;
        float size = radius * Mathf.Clamp01((Lifetime - age) / .22f);
        Vector3 p = transform.position;
        Vector3 step = velocity * dt;
        if (size <= 0) { Finished = true; return; }

        // Include initial overlap, e.g. when a meteor breaks right beside a wing.
        if (Physics.OverlapSphereNonAlloc(p, size, Overlap, Targets, QueryTriggerInteraction.Collide) > 0)
            Impact(Overlap[0], Overlap[0].ClosestPoint(p));
        else if (Physics.SphereCast(p, size, step.normalized, out RaycastHit hit, step.magnitude,
            Targets, QueryTriggerInteraction.Collide))
            Impact(hit.collider, hit.point);
        else
        {
            transform.position = p + step;
            transform.Rotate(spin * dt);
            transform.localScale = Vector3.one * size;
        }
    }

    void Impact(Collider part, Vector3 contact)
    {
        Finished = true;
        var player = part.GetComponentInParent<PlayerHealth>();
        if (player) player.TakeDamage(ShieldDamage, contact);
        else
        {
            var enemy = part.GetComponentInParent<EnemyHealth>();
            if (enemy) enemy.TakeDamage(EnemyDamage, contact);
        }
    }
}
