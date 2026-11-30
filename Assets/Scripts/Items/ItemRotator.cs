using UnityEngine;

public class ItemRotator : MonoBehaviour
{
    public Vector3 rotationSpeed = new Vector3(0f, 120f, 0f);

    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
    }
}