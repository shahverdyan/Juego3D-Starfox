using UnityEngine;

// One of the Warden's two plates. It carries its own EnemyHealth (so the laser stops here and the bomb counts
// it as a separate target) with a health far above any fight, and answers every hit as a blocked one:
// a cold spark, a metallic knock and a short jolt. The core takes no damage.
[RequireComponent(typeof(EnemyHealth))]
public class ArmorPlate : MonoBehaviour
{
    [SerializeField] ParticleSystem blockEffect;
    [SerializeField] AudioSource voice;
    [SerializeField] AudioClip blockClip;
    [SerializeField] Transform visual;
    [SerializeField, Min(0f)] float joltAmplitude = 0.1f;
    [SerializeField, Min(0.01f)] float joltTime = 0.12f;

    EnemyHealth health;
    Vector3 rest, joltDirection;
    float joltStart = -1f;

    public int Blocks { get; private set; }

    // Subscribed in Awake, not OnEnable: the plate must answer even while its GameObject is animated.
    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        health.Hit += OnBlocked;
        if (visual) rest = visual.localPosition;
    }

    void OnDestroy()
    {
        if (health) health.Hit -= OnBlocked;
    }

    public void OnBlocked(Vector3 contact)
    {
        Blocks++;
        if (blockEffect) Instantiate(blockEffect, contact, Quaternion.identity);
        if (voice && blockClip)
        {
            voice.pitch = Random.Range(0.9f, 1.1f);
            voice.PlayOneShot(blockClip);
        }

        Vector3 away = transform.position - contact;
        joltDirection = away.sqrMagnitude > 1e-4f ? transform.InverseTransformDirection(away.normalized) : Vector3.forward;
        joltStart = Time.time;
    }

    void Update()
    {
        if (!visual || joltStart < 0f) return;
        float k = (Time.time - joltStart) / joltTime;
        if (k >= 1f)
        {
            visual.localPosition = rest;
            joltStart = -1f;
            return;
        }
        visual.localPosition = rest + joltDirection * (joltAmplitude * (1f - k));
    }
}
