using UnityEngine;
using UnityEngine.InputSystem;

public class CrosshairFollow : MonoBehaviour
{
    public RectTransform crosshairOuter;
    public RectTransform crosshairInner;

    public float aimSpeed;
    public float targetDistance;

    public float pullTowardCenter;
    public Vector2 innerOffset = Vector2.zero;
    public float horizontalLagOffset;
    public float innerFollowSpeed;

    private Camera mainCamera;
    private Vector3 currentVelocity;

    private Vector2 prevOuterPos;
    private bool hasPrevPos = false;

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
                Vector2 outerPos = new Vector2(screenPoint.x, screenPoint.y);
                crosshairOuter.position = outerPos;
                if (crosshairInner != null)
                {
                    if (!hasPrevPos)
                    {
                        prevOuterPos = outerPos;
                        hasPrevPos = true;
                    }

                    float deltaX = outerPos.x - prevOuterPos.x;
                    prevOuterPos = outerPos;

                    Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                    Vector2 baseInnerPos = Vector2.Lerp(outerPos, screenCenter, pullTowardCenter) + innerOffset;

                    float dynamicHorizontalShift = Mathf.Clamp(deltaX * 2.5f, -horizontalLagOffset, horizontalLagOffset);
                    Vector2 targetInnerPos = baseInnerPos + new Vector2(dynamicHorizontalShift, 0f);

                    float speed = innerFollowSpeed > 0f ? innerFollowSpeed : 10f;
                    crosshairInner.position = Vector2.Lerp(
                        crosshairInner.position,
                        targetInnerPos,
                        Time.deltaTime * speed
                    );
                }

            }
        }
    }
}