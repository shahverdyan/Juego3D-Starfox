using UnityEngine;

// One mesh of an explosion (fireball, flash, shell, ring): grows or shrinks between two radii while its material ages
// from 0 to 1. Meshes are modelled with radius 1, so the radii are world units. The prefab root cleans everything up.
[RequireComponent(typeof(Renderer))]
public class BlastShape : MonoBehaviour
{
    static readonly int AgeId = Shader.PropertyToID("_Age");

    [SerializeField, Min(0f)] float delay;
    [SerializeField, Min(0.01f)] float duration = 0.5f;
    [SerializeField, Min(0f)] float from;
    [SerializeField, Min(0f)] float to = 1f;
    [Tooltip("Off: bursts out and slows down. On: starts slowly and rushes, for a collapse.")]
    [SerializeField] bool rush;
    [Tooltip("Size flicker per second, for an unstable core.")]
    [SerializeField, Min(0f)] float flicker;
    [SerializeField] Vector3 spin;

    Renderer part;
    MaterialPropertyBlock block;
    Quaternion rest;
    float time;

    public float End => delay + duration;
    public float LargestRadius => Mathf.Max(from, to);

    void Awake() => Sample(0f);

    void Update() => Sample(time + Time.deltaTime);

    public void Sample(float seconds)
    {
        if (!part)
        {
            part = GetComponent<Renderer>();
            rest = transform.localRotation;
        }
        time = seconds;
        float age = (time - delay) / duration;
        part.enabled = age >= 0f && age < 1f;
        if (!part.enabled) return;

        float k = rush ? age * age * age : 1f - Mathf.Pow(1f - age, 3f);
        float radius = Mathf.Lerp(from, to, k);
        if (flicker > 0f) radius *= 1f + 0.14f * age * Mathf.Sin(time * flicker * 2f * Mathf.PI);
        transform.localScale = Vector3.one * radius;
        transform.localRotation = rest * Quaternion.Euler(spin * time);

        block ??= new MaterialPropertyBlock();
        block.SetFloat(AgeId, age);
        part.SetPropertyBlock(block);
    }
}
