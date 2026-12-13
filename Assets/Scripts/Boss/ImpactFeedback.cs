using UnityEngine;

// Answer to a hit that does damage: a hot spark at the contact point and a bright tone on the part's own
// AudioSource, so the player can tell a core hit from a blocked one (ArmorPlate) without looking at a bar.
[RequireComponent(typeof(EnemyHealth))]
public class ImpactFeedback : MonoBehaviour
{
    [SerializeField] ParticleSystem effect;
    [SerializeField] AudioSource voice;
    [SerializeField] AudioClip clip;
    [SerializeField] Vector2 pitch = new Vector2(0.95f, 1.1f);

    EnemyHealth health;

    public int Hits { get; private set; }

    // Subscribed in Awake (like ArmorPlate) so it never misses a hit while the part animates.
    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        health.Hit += OnHit;
    }

    void OnDestroy()
    {
        if (health) health.Hit -= OnHit;
    }

    void OnHit(Vector3 contact)
    {
        Hits++;
        if (effect) Instantiate(effect, contact, Quaternion.identity);
        if (voice && clip)
        {
            voice.pitch = Random.Range(pitch.x, pitch.y);
            voice.PlayOneShot(clip);
        }
    }
}
