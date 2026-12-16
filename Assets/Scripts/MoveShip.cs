using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(PlayerHealth))]
public class MoveShip : MonoBehaviour
{
    [Header("Rail")]
    [SerializeField] InputActionAsset controls;
    [SerializeField, Min(0)] float forwardSpeed = 10f;
    [SerializeField, Min(0.1f)] float horizontalSpeed = 7f;
    [SerializeField] Vector2 limits = new Vector2(4, 2.5f);
    [SerializeField, Min(1)] float acceleration = 54f;
    [SerializeField, Min(1)] float braking = 72f;

    [Header("Barrel roll")]
    [SerializeField, Min(0.05f)] float rollDuration = 0.4f;
    [SerializeField, Min(0)] float protection = 0.25f;
    [SerializeField, Min(0)] float cooldown = 1f;
    [SerializeField, Range(0f, 0.2f)] float rollBuffer = 0.1f;

    Rigidbody body;
    RigidbodyInterpolation flightInterpolation;
    PlayerHealth health;
    InputAction move;
    Vector2 input, velocity;
    float rollStart = float.NegativeInfinity;
    float rollRequestedUntil = float.NegativeInfinity;
    int rollDirection = 1;
    float endZ = float.PositiveInfinity;

    public float RailZ => body.position.z;
    public Vector2 Flight => velocity / horizontalSpeed;
    public Vector2 Steering => health.Destroyed ? Vector2.zero : input;
    public bool Rolling => Time.time - rollStart < rollDuration;
    public float RollCharge => Mathf.Clamp01((Time.time - rollStart) / Mathf.Max(cooldown, rollDuration));
    public float RollAngle => -rollDirection * Mathf.SmoothStep(0f, 360f, (Time.time - rollStart) / rollDuration);

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        flightInterpolation = body.interpolation;
        health = GetComponent<PlayerHealth>();
        move = controls.FindAction("Player/Move", true);
    }

    void OnEnable()
    {
        body.interpolation = flightInterpolation;
        move.Enable();
    }
    void OnDisable()
    {
        move.Disable();
        rollRequestedUntil = float.NegativeInfinity;
        input = velocity = Vector2.zero;
    }

    public void RestartAt(float z, float arenaZ)
    {
        endZ = arenaZ;
        input = velocity = Vector2.zero;
        rollStart = float.NegativeInfinity;
        rollDirection = 1;
        // Between physics ticks interpolation can replay the death pose over the new
        // course. Keep the ship at the checkpoint until controls resume after the fade.
        if (!isActiveAndEnabled) body.interpolation = RigidbodyInterpolation.None;
        Vector3 spawn = new Vector3(0f, 0f, z);
        body.position = spawn;
        transform.position = spawn;
    }

    void Update()
    {
        if (health.Destroyed) return;
        input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);

        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame))
            rollRequestedUntil = Time.time + rollBuffer;
        if (Time.time > rollRequestedUntil || RollCharge < 1f) return;
        rollRequestedUntil = float.NegativeInfinity;

        if (Mathf.Abs(input.x) > 0.1f) rollDirection = input.x < 0f ? -1 : 1;
        rollStart = Time.time;
        health.Protect(Mathf.Min(protection, rollDuration));
    }

    void FixedUpdate()
    {
        if (health.Destroyed)
        {
            velocity = Vector2.zero;
            return;
        }

        float dt = Time.fixedDeltaTime;
        float rate = Vector2.Dot(input, velocity) < 0f || input.sqrMagnitude < 0.001f ? braking : acceleration;
        velocity = Vector2.MoveTowards(velocity, input * horizontalSpeed, rate * dt);
        // Keep the forward axis independent of the animated model and remove outward momentum at the walls.
        Vector3 next = body.position + new Vector3(velocity.x, velocity.y, forwardSpeed) * dt;
        if (Mathf.Abs(next.x) >= limits.x) velocity.x = 0f;
        if (Mathf.Abs(next.y) >= limits.y) velocity.y = 0f;
        next.x = Mathf.Clamp(next.x, -limits.x, limits.x);
        next.y = Mathf.Clamp(next.y, -limits.y, limits.y);
        next.z = Mathf.Min(next.z, endZ);
        body.MovePosition(next);
    }
}
