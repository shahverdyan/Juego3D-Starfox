using UnityEngine;

// Collectable dropped by enemies. Spins and bobs; on contact with the living ship it applies its effect once,
// then shrinks and rises while its burst and chord play outside the hierarchy. Left behind, it shrinks away.
[RequireComponent(typeof(SphereCollider))]
public class Pickup : MonoBehaviour
{
    public enum Kind { Shield, Laser, Bomb }

    [SerializeField] Kind kind;
    [SerializeField, Min(0)] int amount = 30;
    [SerializeField] Transform visual;
    [SerializeField] ParticleSystem burst;
    [SerializeField] AudioClip collectClip;
    [SerializeField] AudioClip noEffectClip;
    [SerializeField] float spinSpeed = 90f;
    [SerializeField, Min(0f)] float bobAmplitude = 0.15f;
    [SerializeField, Min(0.05f)] float collectTime = 0.25f;

    Transform player;
    Vector3 visualBase, visualScale;
    float collectedAt, bobPhase;

    public Kind Type => kind;
    public bool Collected { get; private set; }

    public static bool Apply(Kind kind, int amount, GameObject player)
    {
        switch (kind)
        {
            case Kind.Shield:
                return player.TryGetComponent(out IShieldReceiver shield) && shield.Restore(amount);
            case Kind.Laser:
                return player.TryGetComponent(out ILaserReceiver laser) && laser.UpgradeLaser();
            default:
                return player.TryGetComponent(out PlayerWeapons weapons) && weapons.AddBomb();
        }
    }

    public void Track(Transform ship) => player = ship;

    // Returns whether the effect applied. Always collected once by a living ship, even at a cap.
    public bool Collect(GameObject ship)
    {
        if (Collected || !ship) return false;
        if (ship.TryGetComponent(out PlayerHealth health) && health.Destroyed) return false;

        Collected = true;
        collectedAt = Time.time;
        GetComponent<SphereCollider>().enabled = false;
        bool applied = Apply(kind, amount, ship);

        if (burst) Instantiate(burst, transform.position, Quaternion.identity);
        AudioClip clip = applied ? collectClip : noEffectClip;
        if (clip) AudioSource.PlayClipAtPoint(clip, transform.position);
        return applied;
    }

    void Awake()
    {
        if (!visual) visual = transform;
        visualBase = visual.localPosition;
        visualScale = visual.localScale;
        bobPhase = Random.value * Mathf.PI * 2f;
    }

    void Update()
    {
        if (visual != transform) visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);

        if (Collected)
        {
            float k = Mathf.Clamp01((Time.time - collectedAt) / collectTime);
            visual.localScale = visualScale * (1f - Mathf.SmoothStep(0f, 1f, k));
            visual.localPosition = visualBase + Vector3.up * (0.4f * k);
            if (k >= 1f) Destroy(gameObject);
            return;
        }

        visual.localPosition = visualBase + Vector3.up * (bobAmplitude * Mathf.Sin(Time.time * 2.5f + bobPhase));

        // Same rule as CombatWave: shrink once passed, gone 2 u behind. Never a plain vanish.
        if (!player) return;
        float behind = player.position.z - transform.position.z;
        if (behind > 2f) Destroy(gameObject);
        else if (behind > 0f) visual.localScale *= Mathf.Exp(-20f * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out PlayerHealth _))
            Collect(other.attachedRigidbody.gameObject);
    }
}
