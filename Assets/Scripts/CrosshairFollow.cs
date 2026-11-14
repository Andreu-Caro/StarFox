using UnityEngine;

public class CrosshairFollow : MonoBehaviour
{
    public Transform aimPoint3D;
    private RectTransform rectTransform;
    private Camera mainCamera;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        mainCamera = Camera.main;

        if (aimPoint3D == null)
        {
            GameObject found = GameObject.Find("AimPoint");
            if (found != null) aimPoint3D = found.transform;
        }
    }

    void LateUpdate()
    {
        if (aimPoint3D == null || mainCamera == null) return;
        Vector3 screenPoint = mainCamera.WorldToScreenPoint(aimPoint3D.position);

        if (screenPoint.z > 0f)
        {
            rectTransform.position = screenPoint;
        }
    }
}