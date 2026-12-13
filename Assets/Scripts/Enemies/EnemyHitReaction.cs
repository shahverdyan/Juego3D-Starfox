using UnityEngine;

// Visual answer to a laser or bomb hit: a short white flash and a jolt away from the contact point.
// Kept self-contained so it can become the shared ImpactFeedback component in F5.
[RequireComponent(typeof(EnemyHealth))]
public class EnemyHitReaction : MonoBehaviour
{
    [SerializeField] Renderer[] flashRenderers;
    [SerializeField] Transform visual;
    [SerializeField, ColorUsage(false, true)] Color flashColor = Color.white * 2.5f;
    [Tooltip("Emission the parts return to after a flash: black for plain hulls, the glow for the boss core.")]
    [SerializeField, ColorUsage(false, true)] Color restColor = Color.black;
    [SerializeField, Min(0.01f)] float flashTime = 0.08f;
    [SerializeField, Min(0f)] float joltAmplitude = 0.12f;
    [SerializeField, Min(0.01f)] float joltTime = 0.15f;

    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    EnemyHealth health;
    MaterialPropertyBlock block;
    float flashUntil, joltStart = -1f;
    bool flashing;
    Vector3 rest, joltDirection;

    // The boss core changes its resting glow when it enters fury.
    public Color RestColor
    {
        get => restColor;
        set
        {
            restColor = value;
            if (!flashing) SetFlash(value);
        }
    }

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        block = new MaterialPropertyBlock();
        if (visual) rest = visual.localPosition;
    }

    void OnEnable() => health.Hit += OnHit;
    void OnDisable() => health.Hit -= OnHit;

    void OnHit(Vector3 contact)
    {
        flashUntil = Time.time + flashTime;
        SetFlash(flashColor);
        flashing = true;

        Vector3 away = transform.position - contact;
        joltDirection = away.sqrMagnitude > 1e-4f ? transform.InverseTransformDirection(away.normalized) : Vector3.forward;
        joltStart = Time.time;
    }

    void Update()
    {
        if (flashing && Time.time >= flashUntil)
        {
            SetFlash(restColor);
            flashing = false;
        }

        if (!visual || joltStart < 0f) return;
        float k = (Time.time - joltStart) / joltTime;
        if (k >= 1f)
        {
            visual.localPosition = rest;
            joltStart = -1f;
            return;
        }
        // Push back, then settle with a small overshoot.
        visual.localPosition = rest + joltDirection * (joltAmplitude * (1f - k) * Mathf.Cos(k * Mathf.PI * 2f));
    }

    void SetFlash(Color color)
    {
        if (flashRenderers == null) return;
        block ??= new MaterialPropertyBlock();
        foreach (Renderer part in flashRenderers)
        {
            if (!part) continue;
            part.GetPropertyBlock(block);
            block.SetColor(Emission, color);
            part.SetPropertyBlock(block);
        }
    }
}
