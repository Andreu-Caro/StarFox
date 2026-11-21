using UnityEngine;
using UnityEngine.InputSystem;

public class AimPoint : MonoBehaviour
{
    public Transform aimPoint;
    public float targetDistance;
    public float aimSpeed;
          
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (Mouse.current == null || aimPoint == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        Vector3 targetPosition = ray.GetPoint(targetDistance);
        aimPoint.position = targetPosition;

        Vector3 direction = (aimPoint.position - transform.position).normalized;
        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);

        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, aimSpeed * Time.deltaTime);

    }
}
