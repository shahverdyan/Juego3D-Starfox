using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Project after RailCamera has applied its final pose for this frame.
[DefaultExecutionOrder(100)]
public class ShipAim : MonoBehaviour
{
    [SerializeField] Camera view;
    [SerializeField] Transform aimPivot;
    [SerializeField] RectTransform reticle;
    [SerializeField] RectTransform hitMarker;
    [SerializeField] Graphic[] brackets;
    [SerializeField, Min(1)] float aimDistance = 35f;
    [SerializeField, Range(0, 20)] float maxVisualAngle = 7f;
    [SerializeField, Min(0.01f)] float response = 0.07f;

    public Vector3 AimPoint { get; private set; }
    public Ray AimRay { get; private set; }
    bool previousCursor;
    Canvas hud;
    float feedbackUntil;
    Color feedbackColor;
    static readonly Color AimColor = new Color(0.25f, 0.96f, 1f);

    void OnEnable()
    {
        hud = reticle.GetComponentInParent<Canvas>(true).rootCanvas;
        aimPivot.localRotation = Quaternion.identity;
        feedbackUntil = 0f;
        RefreshReticle();
        previousCursor = Cursor.visible;
        Cursor.visible = false;
    }

    void OnDisable() => Cursor.visible = previousCursor;

    public void ConfirmShot(bool hit, bool blocked, bool bomb = false)
    {
        feedbackUntil = Time.time + 0.11f;
        feedbackColor = bomb ? new Color(0.9f, 0.65f, 1f) :
            hit ? Color.white : blocked ? new Color(1f, 0.58f, 0.16f) : AimColor;
        if (hitMarker) hitMarker.gameObject.SetActive(hit);
        RefreshReticle();
    }

    void RefreshReticle()
    {
        float kick = Mathf.Clamp01((feedbackUntil - Time.time) / 0.11f);
        reticle.localScale = Vector3.one * (1f + kick * 0.14f);
        if (brackets != null)
            foreach (var part in brackets) part.color = Color.Lerp(AimColor, feedbackColor, kick);
        if (hitMarker && kick <= 0f) hitMarker.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        Rect rect = view.pixelRect;
        Vector2 pointer = Mouse.current?.position.ReadValue() ?? rect.center;
        // Keep the entire sight visible. Its centre and the projected ray always use the same point.
        Vector2 margin = Vector2.Min(rect.size * 0.5f, reticle.rect.size * (hud.scaleFactor * 0.5f));
        pointer.x = Mathf.Clamp(pointer.x, rect.xMin + margin.x, rect.xMax - margin.x);
        pointer.y = Mathf.Clamp(pointer.y, rect.yMin + margin.y, rect.yMax - margin.y);
        Camera canvasCamera = hud.renderMode == RenderMode.ScreenSpaceOverlay ? null : hud.worldCamera;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)reticle.parent,
            pointer, canvasCamera, out Vector3 position))
            reticle.position = position;
        RefreshReticle();

        AimRay = view.ScreenPointToRay(pointer);
        float depth = transform.position.z + aimDistance - AimRay.origin.z;
        AimPoint = AimRay.GetPoint(depth / AimRay.direction.z);
        Quaternion desired = Quaternion.LookRotation(AimPoint - transform.position);
        Quaternion limited = Quaternion.RotateTowards(Quaternion.identity, desired, maxVisualAngle);
        aimPivot.localRotation = Quaternion.Slerp(aimPivot.localRotation, limited, 1f - Mathf.Exp(-Time.deltaTime / response));
    }
}
