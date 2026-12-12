using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class RockHazard : MonoBehaviour
{
    [SerializeField, Min(1)] int damage = 25;
    [SerializeField] Transform visual;
    Transform player;
    Vector3 originalScale;

    public void Track(Transform ship)
    {
        player = ship;
        originalScale = visual.localScale;
    }

    void LateUpdate()
    {
        // Clear the sight line between the chase camera and the ship after passing a rock.
        if (!player || player.position.z <= transform.position.z) return;
        float behind = player.position.z - transform.position.z;
        visual.localScale = originalScale * (1f - Mathf.SmoothStep(0f, 1f, behind / 1.65f));
        if (behind >= 1.65f) enabled = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null &&
            other.attachedRigidbody.TryGetComponent(out PlayerHealth health))
        {
            health.TakeDamage(damage, other.ClosestPoint(transform.position));
        }
    }
}
