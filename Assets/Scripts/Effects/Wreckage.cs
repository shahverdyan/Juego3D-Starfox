using UnityEngine;

// A piece of hull thrown by an explosion: flies straight, tumbles and shrinks away at the end. Harmless.
public class Wreckage : MonoBehaviour
{
    [SerializeField] Vector3 velocity;
    [SerializeField] Vector3 spin;
    [SerializeField, Min(0.1f)] float life = 1.8f;

    Vector3 size;
    float age;

    public bool Finished { get; private set; }
    public Vector3 Velocity => velocity;

    void Awake() => size = transform.localScale;

    // Tears a part off its owner. It must outlive the owner, so it moves to another parent.
    public static Wreckage Launch(Transform part, Vector3 velocity, Vector3 spin, float life, Transform parent)
    {
        part.SetParent(parent, true);
        // Debris must not stop the pilot's laser.
        foreach (Collider c in part.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        var piece = part.gameObject.AddComponent<Wreckage>();
        piece.velocity = velocity;
        piece.spin = spin;
        piece.life = life;
        piece.size = part.localScale;
        return piece;
    }

    void Update()
    {
        Tick(Time.deltaTime);
        if (Finished) Destroy(gameObject);
    }

    public void Tick(float dt)
    {
        if (Finished) return;
        age += dt;
        transform.position += velocity * dt;
        transform.Rotate(spin * dt, Space.World);
        transform.localScale = size * Mathf.Clamp01((life - age) / (0.3f * life));
        if (age < life) return;
        Finished = true;
    }
}
