using UnityEngine;

// Shared answer to an impact: an effect at the contact point and a short sound. With an EnemyHealth on the same
// object it answers every damaging hit by itself; hazards and enemy contacts call Play when their damage lands.
// Calls closer than minInterval are grouped, so a bomb or a double contact never stacks the same sound.
public class ImpactFeedback : MonoBehaviour
{
    [SerializeField] ParticleSystem effect;
    [Tooltip("Optional. Without it the clip plays at the contact point and survives the object.")]
    [SerializeField] AudioSource voice;
    [SerializeField] AudioClip clip;
    [SerializeField] Vector2 pitch = new Vector2(0.95f, 1.1f);
    [SerializeField, Range(0f, 1f)] float volume = 1f;
    [SerializeField, Min(0f)] float minInterval = 0.05f;
    [Tooltip("Without a voice: 3D share of the sound. Low, because the listener rides 4.45 u behind the ship.")]
    [SerializeField, Range(0f, 1f)] float spatialBlend = 0.3f;

    EnemyHealth health;
    float lastAt;

    public int Hits { get; private set; }

    // Subscribed in Awake (like ArmorPlate) so it never misses a hit while the part animates.
    void Awake()
    {
        if (TryGetComponent(out health)) health.Hit += Play;
    }

    void OnDestroy()
    {
        if (health) health.Hit -= Play;
    }

    public void Play(Vector3 point) => Play(point, Time.time);

    public bool Play(Vector3 point, float now)
    {
        if (Hits > 0 && now - lastAt < minInterval) return false;
        Hits++;
        lastAt = now;

        if (effect) Instantiate(effect, point, Quaternion.identity);
        if (!clip) return true;
        if (voice)
        {
            voice.pitch = Random.Range(pitch.x, pitch.y);
            voice.PlayOneShot(clip, volume);
        }
        else PlayAt(point);
        return true;
    }

    // Like PlayClipAtPoint, but mostly 2D so the gain survives the distance to the camera.
    void PlayAt(Vector3 point)
    {
        var go = new GameObject("ImpactSound");
        go.transform.position = point;
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = spatialBlend;
        source.pitch = Random.Range(pitch.x, pitch.y);
        source.Play();
        Destroy(go, clip.length / Mathf.Max(0.01f, source.pitch) + 0.1f);
    }
}
