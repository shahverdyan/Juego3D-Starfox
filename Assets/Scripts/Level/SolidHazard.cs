using UnityEngine;

// Box-shaped counterpart of RockHazard for gate beams and near beacon columns: contact damage through
// PlayerHealth.TakeDamage (so protection and the barrel roll avoid it). Once passed it shrinks away so it never
// blocks the chase camera's view of the ship.
[RequireComponent(typeof(BoxCollider))]
public class SolidHazard : MonoBehaviour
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
        if (visual) originalScale = visual.localScale;
    }

    public bool Touch(Rigidbody body) => HazardRules.Touch(GetComponent<BoxCollider>(), body, damage, feedback);

    void LateUpdate()
    {
        if (player && HazardRules.FadePassed(visual, originalScale, player.position.z - transform.position.z)) enabled = false;
    }

    void OnTriggerEnter(Collider other) => Touch(other.attachedRigidbody);
}
