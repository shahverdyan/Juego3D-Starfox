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
        else PlayAt(clip, point, volume, spatialBlend, Random.Range(pitch.x, pitch.y));
        return true;
    }

    // Like AudioSource.PlayClipAtPoint, but mostly 2D: the listener rides on the camera, about 4.45 u behind the
    // ship, and a fully 3D source loses ~80 % of its gain on the way. Shared by every one-shot played at a point.
    public static void PlayAt(AudioClip clip, Vector3 point, float volume, float spatialBlend = 0.3f, float pitch = 1f)
    {
        if (!clip) return;
        var go = new GameObject("ImpactSound");
        go.transform.position = point;
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = spatialBlend;
        source.pitch = pitch;
        source.Play();
        Destroy(go, clip.length / Mathf.Max(0.01f, pitch) + 0.1f);
    }
}
