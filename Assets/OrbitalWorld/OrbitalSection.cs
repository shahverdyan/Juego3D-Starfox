using UnityEngine;

// Visuals only. The encounter next to this prefab owns all collisions, drops and triggers.
public sealed class OrbitalSection : MonoBehaviour
{
    [SerializeField, Range(0, 1)] float starDensity = 1f;
    [Tooltip("Local Z of entrance and exit. Leave both at zero for open sky.")]
    [SerializeField] Vector2 gallery;
    [SerializeField, Min(1)] float lampInterval = 11;
    [SerializeField] Transform[] rotors = System.Array.Empty<Transform>();
    [SerializeField] Transform[] driftingOre = System.Array.Empty<Transform>();

    public float StarDensity => starDensity;
    public bool HasGallery => gallery.y > gallery.x;
    public Vector4 Lighting(float origin) => new Vector4(origin + gallery.x, origin + gallery.y, lampInterval, 1);

    void Update()
    {
        float t = Time.timeSinceLevelLoad;
        for (int i = 0; i < rotors.Length; ++i)
            if (rotors[i]) rotors[i].localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 1 : -1) * (t * 9 + 14 * i));
        for (int i = 0; i < driftingOre.Length; ++i)
            if (driftingOre[i]) driftingOre[i].Rotate(Vector3.up, (2 + i % 5) * Time.deltaTime, Space.World);
    }
}
