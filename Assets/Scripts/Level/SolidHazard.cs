using UnityEngine;

// Box-shaped counterpart of RockHazard for gate beams and near beacon columns: contact damage through
// PlayerHealth.TakeDamage (so protection and the barrel roll avoid it). Once passed it shrinks away so it never
// blocks the chase camera's view of the ship.
[RequireComponent(typeof(BoxCollider))]
public class SolidHazard : MonoBehaviour
{
    const float FadeDistance = 1.65f;

    [SerializeField, Min(1)] int damage = 25;
    [SerializeField] Transform visual;
    [Tooltip("Optional spark and thud at the contact point, only when the hit does damage.")]
    [SerializeField] ImpactFeedback feedback;

    Transform player;
    Vector3 originalScale;

    public void Track(Transform ship)
    {
        player = ship;
        if (visual) originalScale = visual.localScale;
    }

    public bool Touch(Rigidbody body)
    {
        if (!body || !body.TryGetComponent(out PlayerHealth health)) return false;
        Vector3 contact = GetComponent<BoxCollider>().ClosestPoint(body.position);
        if (!health.TakeDamage(damage, contact)) return false;
        if (feedback) feedback.Play(contact);
        return true;
    }

    void LateUpdate()
    {
        if (!player || !visual || player.position.z <= transform.position.z) return;
        float behind = player.position.z - transform.position.z;
        visual.localScale = originalScale * (1f - Mathf.SmoothStep(0f, 1f, behind / FadeDistance));
        if (behind >= FadeDistance) enabled = false;
    }

    void OnTriggerEnter(Collider other) => Touch(other.attachedRigidbody);
}
