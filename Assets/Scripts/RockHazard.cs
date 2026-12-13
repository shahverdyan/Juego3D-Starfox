using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class RockHazard : MonoBehaviour
{
    [SerializeField, Min(1)] int damage = 25;
    [SerializeField] Transform visual;
    [Tooltip("Optional spark and thud at the contact point, only when the hit does damage.")]
    [SerializeField] ImpactFeedback feedback;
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

    public bool Touch(Rigidbody body)
    {
        if (!body || !body.TryGetComponent(out PlayerHealth health)) return false;
        Vector3 contact = GetComponent<SphereCollider>().ClosestPoint(body.position);
        if (!health.TakeDamage(damage, contact)) return false;
        if (feedback) feedback.Play(contact);
        return true;
    }

    void OnTriggerEnter(Collider other) => Touch(other.attachedRigidbody);
}
