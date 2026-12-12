using UnityEngine;

[RequireComponent(typeof(Camera))]
public class RailCamera : MonoBehaviour
{
    [SerializeField] MoveShip target;
    [Tooltip("Apparent ship size. Scales the chase offset without changing the lens or hitbox.")]
    [SerializeField, Range(1f, 1.6f)] float framing = 1.35f;
    [SerializeField, Min(1)] float distance = 4.45f;
    [SerializeField] float height = 1.45f;
    [SerializeField] float pitch = 12.5f;
    [SerializeField, Range(0, 1)] float follow = 0.5f;
    [SerializeField, Range(0, 15)] float bank = 6f;
    [SerializeField, Min(0.01f)] float smoothTime = 0.18f;
    [SerializeField] Vector2 maxLag = new Vector2(2.4f, 1.15f);

    Camera view;
    Vector2 offset, offsetRate;
    float tilt, tiltRate;

    void OnEnable()
    {
        view = GetComponent<Camera>();
        Snap();
    }

    // A respawn or checkpoint jump must not pan across the previous section.
    public void Snap()
    {
        offset = (Vector2)target.transform.position * follow;
        offsetRate = Vector2.zero;
        tilt = tiltRate = 0f;
        ApplyPose();
    }

    void LateUpdate()
    {
        Vector2 desired = (Vector2)target.transform.position * follow;
        offset = Vector2.SmoothDamp(offset, desired, ref offsetRate, smoothTime);
        float turn = Mathf.Lerp(target.Steering.x, target.Flight.x, 0.7f);
        tilt = Mathf.SmoothDamp(tilt, -turn * bank, ref tiltRate, smoothTime);
        ApplyPose();
    }

    void ApplyPose()
    {
        // Limit screen drift at the edges, especially during a fast descent.
        Vector3 ship = target.transform.position;
        float halfWidth = distance * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f) * view.aspect;
        float sideLimit = Mathf.Min(maxLag.x, halfWidth * 0.65f);
        Vector3 boom = new Vector3(
            Mathf.Clamp(offset.x - ship.x, -sideLimit, sideLimit),
            height + Mathf.Clamp(offset.y - ship.y, -maxLag.y, maxLag.y),
            -distance);
        Vector3 position = ship + boom / framing;
        transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, 0, tilt));
    }
}
