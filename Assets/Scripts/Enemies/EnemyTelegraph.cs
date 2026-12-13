using UnityEngine;

// Attack warning: the eye pulses faster and brighter and a tone plays. Reusable by the boss (F4).
public class EnemyTelegraph : MonoBehaviour
{
    [SerializeField] Renderer[] eyes;
    [SerializeField, ColorUsage(false, true)] Color idleColor = new Color(1f, 0.42f, 0.1f) * 0.8f;
    [SerializeField, ColorUsage(false, true)] Color warnColor = new Color(1f, 0.42f, 0.1f) * 7f;
    [SerializeField, Min(0.1f)] float pulseHz = 9f;
    [SerializeField] AudioSource voice;
    [SerializeField] AudioClip warnClip;

    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock block;
    float warnStart, warnUntil;
    bool lit;

    public bool Warning => Time.time < warnUntil;
    public Color IdleColor => idleColor;

    // The boss recolours its crown when it enters fury.
    public void SetPalette(Color idle, Color warn)
    {
        idleColor = idle;
        warnColor = warn;
        if (!Warning) Apply(idleColor);
    }

    public void Warn(float seconds)
    {
        warnStart = Time.time;
        warnUntil = Time.time + seconds;
        if (voice && warnClip)
        {
            voice.pitch = Random.Range(0.95f, 1.05f);
            voice.PlayOneShot(warnClip);
        }
    }

    public void Stop()
    {
        warnUntil = 0f;
        Apply(idleColor);
    }

    void OnEnable() => Apply(idleColor);

    void Update()
    {
        if (!Warning)
        {
            if (lit) Apply(idleColor);
            return;
        }

        // Pulse speeds up towards the moment the attack commits.
        float progress = Mathf.InverseLerp(warnStart, warnUntil, Time.time);
        float hz = pulseHz * Mathf.Lerp(0.6f, 1.6f, progress);
        float k = 0.5f + 0.5f * Mathf.Sin((Time.time - warnStart) * hz * 2f * Mathf.PI);
        Apply(Color.Lerp(idleColor, warnColor, Mathf.Max(k, progress * progress)));
        lit = true;
    }

    void Apply(Color color)
    {
        lit = false;
        if (eyes == null) return;
        block ??= new MaterialPropertyBlock();
        foreach (Renderer eye in eyes)
        {
            if (!eye) continue;
            eye.GetPropertyBlock(block);
            block.SetColor(Emission, color);
            eye.SetPropertyBlock(block);
        }
    }
}
