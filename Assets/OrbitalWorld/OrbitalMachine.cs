using UnityEngine;

// Mesh pivots live in flight coordinates. Every moving part belongs to its block.
public sealed class OrbitalMachine : MonoBehaviour
{
    public enum Motion { Spindle, Wheel, Transit }

    [SerializeField] Motion motion;
    [SerializeField] float speed;
    [SerializeField] float phase;
    const float HalfTrack = 125f; // Hide both ends beyond the 114-unit scenery fade.
    Vector3 origin;
    Quaternion rest;

    void Awake()
    {
        origin = transform.localPosition;
        rest = transform.localRotation;
    }

    void Update()
    {
        float travel = Time.timeSinceLevelLoad * speed + phase;
        if (motion == Motion.Transit)
        {
            float x = Mathf.Repeat(travel + HalfTrack, 2 * HalfTrack) - HalfTrack;
            transform.localPosition = origin + Vector3.right * x;
        }
        else
        {
            var axis = motion == Motion.Spindle ? Vector3.up : Vector3.forward;
            transform.localRotation = Quaternion.AngleAxis(travel, axis) * rest;
        }
    }

#if UNITY_EDITOR
    public void Configure(Motion type, float rate, float offset)
    {
        motion = type;
        speed = rate;
        phase = offset;
    }
#endif
}
