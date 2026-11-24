using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform player;
    public Transform followTarget;

    [Header("Distancia")]
    public float followDistance = 16f;

    [Header("Persecución estilo Star Fox 64")]
    [Range(0f, 1f)] public float followFactorX = 0.65f;
    [Range(0f, 1f)] public float followFactorY = 0.55f;
    public float smoothTimeX = 0.08f;
    public float smoothTimeY = 0.08f;
    public float minCameraY = 0.5f;

    [Header("Margen de seguridad en pantalla")]
    [Range(0.05f, 0.4f)] public float margenBordeX = 0.16f; // 0.16 = la nave nunca pasa del 16% del borde izquierdo/derecho
    [Range(0.05f, 0.4f)] public float margenBordeY = 0.16f; // 0.16 = la nave nunca pasa del 16% del borde superior/inferior

    private float velocityX = 0f;
    private float velocityY = 0f;
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (player == null && followTarget == null) return;

        Transform objetivo = player != null ? player : followTarget;

        float centroRailX = followTarget != null ? followTarget.position.x : 0f;
        float centroRailY = followTarget != null ? followTarget.position.y : 1.67f;

        float targetX = Mathf.Lerp(centroRailX, objetivo.position.x, followFactorX);
        float targetY = Mathf.Lerp(centroRailY, objetivo.position.y, followFactorY);
        targetY = Mathf.Max(minCameraY, targetY);

        float smoothX = Mathf.SmoothDamp(transform.position.x, targetX, ref velocityX, smoothTimeX);
        float smoothY = Mathf.SmoothDamp(transform.position.y, targetY, ref velocityY, smoothTimeY);

        // Impide que la nave salga de los márgenes visibles de la cámara en cualquier resolución
        if (cam != null)
        {
            Vector3 centro = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, followDistance));
            Vector3 bordeX = cam.ViewportToWorldPoint(new Vector3(margenBordeX, 0.5f, followDistance));
            Vector3 bordeY = cam.ViewportToWorldPoint(new Vector3(0.5f, margenBordeY, followDistance));

            float maxDesfaseX = Vector3.Distance(centro, bordeX);
            float maxDesfaseY = Vector3.Distance(centro, bordeY);

            smoothX = Mathf.Clamp(smoothX, objetivo.position.x - maxDesfaseX, objetivo.position.x + maxDesfaseX);
            smoothY = Mathf.Clamp(smoothY, objetivo.position.y - maxDesfaseY, objetivo.position.y + maxDesfaseY);
        }

        float targetZ = objetivo.position.z - followDistance;
        transform.position = new Vector3(smoothX, smoothY, targetZ);

        if (followTarget != null)
        {
            transform.rotation = followTarget.rotation;
        }
    }
}