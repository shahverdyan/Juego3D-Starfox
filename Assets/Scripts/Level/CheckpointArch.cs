using System;
using UnityEngine;

// Double lit arch spanning the whole flight box. The living ship crossing it raises Crossed(index) once; A's
// RunController stores it as the respawn point. Response: lights flare from dim to bright cyan, a ring expands
// and fades, and a rising tone plays. Pillars sit outside the reachable area and never damage.
[RequireComponent(typeof(BoxCollider))]
public class CheckpointArch : MonoBehaviour
{
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField, Range(1, 2)] int index = 1;
    [SerializeField] Renderer[] lights;
    [SerializeField] Transform wave;
    [SerializeField] AudioSource voice;
    [SerializeField] AudioClip crossClip;
    [SerializeField, ColorUsage(false, true)] Color idleEmission = new Color(0.1f, 0.45f, 0.5f);
    [SerializeField, ColorUsage(false, true)] Color litEmission = new Color(0.9f, 4.5f, 5f);
    [SerializeField, Min(0.05f)] float waveTime = 0.6f;

    MaterialPropertyBlock block;
    bool crossed;
    float crossedAt;

    public int Index => index;
    public event Action<int> Crossed;

    public void Configure(int checkpointIndex) => index = checkpointIndex;

    public bool Cross(PlayerHealth player)
    {
        if (crossed || !player || player.Destroyed) return false;
        crossed = true;
        crossedAt = Time.time;
        if (voice && crossClip) voice.PlayOneShot(crossClip);
        if (wave) wave.gameObject.SetActive(true);
        Crossed?.Invoke(index);
        return true;
    }

    void Awake()
    {
        if (wave) wave.gameObject.SetActive(false);
        Paint(idleEmission);
    }

    void Update()
    {
        if (!crossed) return;
        float k = Mathf.Clamp01((Time.time - crossedAt) / waveTime);
        Paint(Color.Lerp(litEmission * 1.6f, litEmission, k));
        if (!wave) return;
        // Ring grows to three times its size and thins out instead of vanishing.
        float grow = Mathf.Lerp(1f, 3f, Mathf.SmoothStep(0f, 1f, k));
        float thin = 1f - k;
        wave.localScale = new Vector3(grow, grow, Mathf.Max(0.001f, thin));
        if (k >= 1f) wave.gameObject.SetActive(false);
    }

    void Paint(Color emission)
    {
        if (lights == null) return;
        block ??= new MaterialPropertyBlock();
        foreach (Renderer light in lights)
        {
            if (!light) continue;
            light.GetPropertyBlock(block);
            block.SetColor(EmissionId, emission);
            light.SetPropertyBlock(block);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out PlayerHealth health))
            Cross(health);
    }
}
