using UnityEngine;

[RequireComponent(typeof(MoveShip))]
public class ShipVisuals : MonoBehaviour
{
    [SerializeField] Transform flightPivot;
    [SerializeField] Transform rollPivot;
    [Tooltip("Bank held while steering, even at the edge of the rail.")]
    [SerializeField, Range(0, 60)] float bank = 30f;
    [Tooltip("Extra bank as the ship picks up sideways speed.")]
    [SerializeField, Range(0, 30)] float extraBank = 20f;
    [SerializeField, Range(0, 35)] float pitch = 15f;
    [SerializeField, Range(0, 20)] float yaw = 8f;
    [SerializeField, Min(0.01f)] float smoothTime = 0.1f;

    MoveShip ship;
    Vector2 nose, noseRate;
    float tilt, tiltRate;

    void Awake() => ship = GetComponent<MoveShip>();

    public void ResetPose()
    {
        nose = noseRate = Vector2.zero;
        tilt = tiltRate = 0f;
        flightPivot.localRotation = rollPivot.localRotation = Quaternion.identity;
    }

    void LateUpdate()
    {
        Vector2 steering = ship.Steering;
        Vector2 flight = ship.Flight;

        // Lead with the wings. Keep diagonals expressive without changing physical speed.
        float turn = Mathf.Clamp(steering.x * 1.25f, -1f, 1f);
        float desiredTilt = -bank * turn - extraBank * flight.x;
        float bankTime = smoothTime * (Mathf.Abs(turn) > 0.01f ? 0.72f : 1.3f);
        tilt = Mathf.SmoothDamp(tilt, desiredTilt, ref tiltRate, bankTime);

        // The nose follows the bank, then settles as momentum dies away.
        Vector2 heading = Vector2.Lerp(steering, flight, 0.65f);
        nose = Vector2.SmoothDamp(nose, heading, ref noseRate, smoothTime);
        flightPivot.localRotation = Quaternion.Euler(-pitch * nose.y, yaw * nose.x, tilt);
        rollPivot.localRotation = Quaternion.AngleAxis(ship.RollAngle, Vector3.forward);
    }
}
