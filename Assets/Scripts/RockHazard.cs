using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class RockHazard : MonoBehaviour
{
    [SerializeField, Min(1)] int damage = 25;
    [SerializeField] Transform visual;
    [Tooltip("Optional spark and thud at the contact point, only when the hit does damage.")]
    [SerializeField] ImpactFeedback feedback;
    Transform player;
    Vector3 originalScale;
    Mesh fragment;
    MeshRenderer surface;
    SphereCollider sphere;
    MaterialPropertyBlock heat;
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    float flash;
    public int HitsLeft { get; private set; }

    public void ReplaceVisual(Transform model, Mesh brokenPiece)
    {
        if (visual && visual != transform) visual.gameObject.SetActive(false);
        visual = model;
        originalScale = model.localScale;
        fragment = brokenPiece;
        surface = model.GetComponent<MeshRenderer>();
        sphere = GetComponent<SphereCollider>();
        HitsLeft = sphere.radius * transform.lossyScale.x > 1.12f ? 7 : 6;
    }

    // One registered beam hit, independent of the laser's damage against a ship.
    public bool LaserHit(Transform temporary)
    {
        if (HitsLeft <= 0 || !sphere.enabled || !isActiveAndEnabled) return false;
        if (HitsLeft == 1) return Shatter(temporary);
        HitsLeft--;
        heat ??= new MaterialPropertyBlock();
        flash = .085f;
        ShowHeat();
        return false;
    }

    // Breaks at once, whatever the laser had left to do: its last hit or a bomb.
    public bool Shatter(Transform temporary)
    {
        if (HitsLeft <= 0 || !sphere.enabled || !isActiveAndEnabled) return false;
        HitsLeft = 0;
        Vector3 center = sphere.bounds.center;
        float radius = sphere.bounds.extents.x;
        sphere.enabled = false;
        if (feedback) feedback.Play(center);
        MeteorFragment.Burst(center, radius, fragment, surface.sharedMaterial, temporary);
        // The block owns the disabled original until TileDestroy unloads it.
        gameObject.SetActive(false);
        return true;
    }

    void ShowHeat()
    {
        float glow = .42f * (flash / .085f) + .28f / HitsLeft;
        heat.SetColor(Emission, new Color(glow, glow * .32f, glow * .045f));
        surface.SetPropertyBlock(heat);
    }

    public void Track(Transform ship)
    {
        player = ship;
        if (visual) originalScale = visual.localScale;
    }

    void LateUpdate()
    {
        if (flash > 0)
        {
            flash = Mathf.Max(0, flash - Time.deltaTime);
            ShowHeat();
        }
        // Clear the sight line between the chase camera and the ship after passing a rock.
        if (player && HazardRules.FadePassed(visual, originalScale, player.position.z - transform.position.z)) enabled = false;
    }

    public bool Touch(Rigidbody body) => HazardRules.Touch(GetComponent<SphereCollider>(), body, damage, feedback);

    void OnTriggerEnter(Collider other) => Touch(other.attachedRigidbody);
}
