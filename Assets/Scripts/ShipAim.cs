using UnityEngine;
using UnityEngine.InputSystem;

// Project after RailCamera has applied its final pose for this frame.
[DefaultExecutionOrder(100)]
public class ShipAim : MonoBehaviour
{
    [SerializeField] Camera view;
    [SerializeField] Transform aimPivot;
    [SerializeField] RectTransform reticle;
    [SerializeField, Min(1)] float aimDistance = 35f;
    [SerializeField, Range(0, 20)] float maxVisualAngle = 7f;
    [SerializeField, Min(0.01f)] float response = 0.07f;

    public Vector3 AimPoint { get; private set; }
    public Ray AimRay { get; private set; }
    bool previousCursor;

    void OnEnable()
    {
        aimPivot.localRotation = Quaternion.identity;
        previousCursor = Cursor.visible;
        Cursor.visible = false;
    }

    void OnDisable() => Cursor.visible = previousCursor;

    void LateUpdate()
    {
        Rect rect = view.pixelRect;
        Vector2 pointer = Mouse.current?.position.ReadValue() ?? rect.center;
        pointer.x = Mathf.Clamp(pointer.x, rect.xMin, rect.xMax);
        pointer.y = Mathf.Clamp(pointer.y, rect.yMin, rect.yMax);
        reticle.position = pointer;

        AimRay = view.ScreenPointToRay(pointer);
        float depth = transform.position.z + aimDistance - AimRay.origin.z;
        AimPoint = AimRay.GetPoint(depth / AimRay.direction.z);
        Quaternion desired = Quaternion.LookRotation(AimPoint - transform.position);
        Quaternion limited = Quaternion.RotateTowards(Quaternion.identity, desired, maxVisualAngle);
        aimPivot.localRotation = Quaternion.Slerp(aimPivot.localRotation, limited, 1f - Mathf.Exp(-Time.deltaTime / response));
    }
}
