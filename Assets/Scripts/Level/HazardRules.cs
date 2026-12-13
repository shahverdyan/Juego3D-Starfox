using UnityEngine;

// Rules shared by the rock (RockHazard) and the box-shaped solids (SolidHazard): contact damage that only answers
// when it lands, and the shrink that clears the chase camera's view once the ship has passed.
public static class HazardRules
{
    public const float FadeDistance = 1.65f;

    // Damage through PlayerHealth (so protection and the barrel roll avoid it), then the spark and thud.
    public static bool Touch(Collider own, Rigidbody body, int damage, ImpactFeedback feedback)
    {
        if (!body || !body.TryGetComponent(out PlayerHealth health)) return false;
        Vector3 contact = own ? own.ClosestPoint(body.position) : body.position;
        if (!health.TakeDamage(damage, contact)) return false;
        if (feedback) feedback.Play(contact);
        return true;
    }

    // Scales the visual down over FadeDistance behind the ship. Returns true once it is gone.
    public static bool FadePassed(Transform visual, Vector3 originalScale, float behind)
    {
        if (behind <= 0f) return false;
        if (visual) visual.localScale = originalScale * (1f - Mathf.SmoothStep(0f, 1f, behind / FadeDistance));
        return behind >= FadeDistance;
    }
}
