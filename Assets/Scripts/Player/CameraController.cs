using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform player;
    public Transform followTarget;

    public float followDistance = 22f;
    public float smoothTime = 0.2f;

    private float velocityX = 0f;
    private float velocityY = 0f;

    void LateUpdate()
    {
        if (followTarget == null && player == null) return;

        // Usa 'player' (Ship) como referencia principal en Z para que, si rebota al chocar, la cámara retroceda con ella
        Transform objetivoZ = player != null ? player : followTarget;
        Transform objetivoXY = followTarget != null ? followTarget : player;

        float targetZ = objetivoZ.position.z - followDistance;
        float smoothX = Mathf.SmoothDamp(transform.position.x, objetivoXY.position.x, ref velocityX, smoothTime);
        float smoothY = Mathf.SmoothDamp(transform.position.y, objetivoXY.position.y, ref velocityY, smoothTime);

        transform.position = new Vector3(smoothX, smoothY, targetZ);

        if (followTarget != null)
        {
            transform.rotation = followTarget.rotation;
        }
    }
}