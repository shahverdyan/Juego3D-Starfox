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
        if (visual) originalScale = visual.localScale;
    }

    void LateUpdate()
    {
        // Clear the sight line between the chase camera and the ship after passing a rock.
        if (player && HazardRules.FadePassed(visual, originalScale, player.position.z - transform.position.z)) enabled = false;
    }

    public bool Touch(Rigidbody body) => HazardRules.Touch(GetComponent<SphereCollider>(), body, damage, feedback);

    void OnTriggerEnter(Collider other) => Touch(other.attachedRigidbody);
}
