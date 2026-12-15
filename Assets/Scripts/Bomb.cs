using System.Collections.Generic;
using UnityEngine;

public class Bomb : MonoBehaviour
{
    [SerializeField, Min(0.1f)] float speed = 42f;
    [SerializeField, Min(0.1f)] float range = 35f;
    [SerializeField, Min(0.01f)] float contactRadius = 0.16f;
    [SerializeField, Min(0.1f)] float blastRadius = 4.5f;
    [SerializeField, Min(1)] int damage = 60;
    [SerializeField] LayerMask enemyLayers;
    [SerializeField] ParticleSystem blastEffect;

    LayerMask obstaclesAndEnemies;
    ContactPulse pulse;
    float remaining;
    public float Range => range;

    public void Launch(LayerMask contactLayers, ContactPulse contactPulse = null)
    {
        pulse = contactPulse;
        obstaclesAndEnemies = contactLayers;
        remaining = range;
    }

    void FixedUpdate()
    {
        if (remaining <= 0f) return;
        // A moving enemy can enter the starting sphere between consecutive sweeps.
        if (Physics.CheckSphere(transform.position, contactRadius, obstaclesAndEnemies, QueryTriggerInteraction.Collide))
        {
            Detonate();
            return;
        }

        float step = Mathf.Min(speed * Time.fixedDeltaTime, remaining);
        Vector3 direction = transform.forward;
        if (Physics.SphereCast(transform.position, contactRadius, direction, out RaycastHit hit,
                step, obstaclesAndEnemies, QueryTriggerInteraction.Collide))
        {
            transform.position += direction * hit.distance;
            Detonate();
            return;
        }

        transform.position += direction * step;
        remaining -= step;
        if (remaining <= 0f) Detonate();
    }

    void Detonate()
    {
        remaining = 0f;
        Vector3 center = transform.position;
        DamageArea(center, transform.parent);

        ParticleSystem burst = Instantiate(blastEffect, center, Quaternion.identity, transform.parent);
        if (pulse) pulse.Emit(center, new Color(0.87f, 0.52f, 1f), blastRadius, transform.parent);
        var main = burst.main;
        main.startSpeed = blastRadius / main.startLifetime.constant;
        Destroy(gameObject);
    }

    // Every enemy in the radius is hit once and every rock breaks, with the same debris as under the laser.
    public void DamageArea(Vector3 center, Transform temporary)
    {
        var damaged = new HashSet<EnemyHealth>();
        foreach (Collider part in Physics.OverlapSphere(center, blastRadius, enemyLayers, QueryTriggerInteraction.Collide))
        {
            EnemyHealth enemy = part.GetComponentInParent<EnemyHealth>();
            if (enemy && damaged.Add(enemy))
                enemy.TakeDamage(damage, part.ClosestPoint(center));
        }
        foreach (Collider part in Physics.OverlapSphere(center, blastRadius, Layers.Mask(Layers.Hazard), QueryTriggerInteraction.Collide))
            if (part.TryGetComponent(out RockHazard rock)) rock.Shatter(temporary);
    }
}
