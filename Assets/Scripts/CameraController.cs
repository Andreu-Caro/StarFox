using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform player;
    public Transform followTarget;

    public float followDistance = 22f;
    public float smoothTime = 0.2f;

    private Vector3 velocity = Vector3.zero;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (followTarget == null) return;

        Vector3 targetPos = followTarget.position + (followTarget.forward * -followDistance);

        transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, smoothTime);

        if (player != null)
        {
            transform.rotation = followTarget.rotation;
        }
    }
}
