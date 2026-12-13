using UnityEngine;

// A short hollow ripple. World impacts stay at the contact, shield pulses follow the ship.
[RequireComponent(typeof(LineRenderer))]
public class ContactPulse : MonoBehaviour
{
    [SerializeField, Min(0.01f)] float duration = 0.19f;
    LineRenderer ring;
    Transform follow;
    float start, size;
    Color tint;

    public void Emit(Vector3 point, Color color, float radius, Transform parent, Transform target = null)
    {
        var pulse = Instantiate(this, point, Quaternion.identity, parent);
        pulse.follow = target;
        pulse.ring = pulse.GetComponent<LineRenderer>();
        pulse.size = radius;
        pulse.tint = color;
        pulse.start = Time.time;
        pulse.Animate(0f);
    }

    void LateUpdate()
    {
        float t = (Time.time - start) / duration;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        if (follow) transform.position = follow.position;
        Animate(t);
    }

    void Animate(float t)
    {
        float remaining = 1f - t;
        transform.localScale = Vector3.one * (size * (1f - 0.8f * remaining * remaining));
        ring.widthMultiplier = Mathf.Clamp(size * 0.085f, 0.018f, 0.055f) * remaining;
        Color color = tint;
        color.a *= remaining;
        ring.startColor = ring.endColor = color;
    }
}
