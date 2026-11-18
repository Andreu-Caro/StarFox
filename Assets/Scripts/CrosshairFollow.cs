using UnityEngine;
using UnityEngine.InputSystem;

public class CrosshairFollow : MonoBehaviour
{
    public RectTransform crosshairOuter;
    public RectTransform crosshairInner;

    public float aimSpeed;
    public float targetDistance;

    private Camera mainCamera;
    private Vector3 currentVelocity;

    void Start()
    {
        mainCamera = Camera.main;

        if (crosshairOuter != null) crosshairOuter.gameObject.SetActive(true);
        if (crosshairInner != null) crosshairInner.gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        if (mainCamera == null || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        Vector3 mouseRayPoint = mainCamera.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, targetDistance));

        transform.position = Vector3.Lerp(transform.position, mouseRayPoint, Time.deltaTime * aimSpeed);

        if (crosshairOuter != null)
        {
            Vector3 screenPoint = mainCamera.WorldToScreenPoint(transform.position);

            if (screenPoint.z > 0f)
            {
                if (crosshairOuter != null) crosshairOuter.position = screenPoint;
                if (crosshairInner != null) crosshairInner.position = screenPoint;
            }
        }
    }
}