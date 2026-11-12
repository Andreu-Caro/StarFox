using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MoveShip : MonoBehaviour
{
    public float forwardSpeed, horizontalSpeed, verticalSpeed;
    public InputAction moveAction;

    public float maxTiltAngle = 35f; // Angle màxim d'inclinació
    public float tiltSpeed = 12f;    // Velocitat a la qual s'inclina

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        Vector3 velocity = transform.forward * forwardSpeed;

        Vector2 input = moveAction.ReadValue<Vector2>();

        velocity += input.x * horizontalSpeed * Vector3.right;
        velocity += input.y * verticalSpeed * Vector3.up;

        Vector3 pos = transform.position + velocity * Time.fixedDeltaTime;
        //Limits en X
        if (pos.x > 2.0f)
            pos.x = 2.0f;
        if (pos.x < -2.0f)
            pos.x = -2.0f;
        //Limits en Y
        if (pos.y > 2.0f)
            pos.y = 2.0f;
        if (pos.y < -2.0f)
            pos.y = -2.0f;

        GetComponent<Rigidbody>().MovePosition(pos);

        // Inclinem la nau a l'eix Z segons l'input horitzontal (A i D)
        float targetTilt = -input.x * maxTiltAngle;

        // Si vols que també s'inclini lleugerament amunt/avall (opcional), pots jugar amb l'eix X
        float targetPitch = input.y * (maxTiltAngle / 2f);

        Quaternion targetRotation = Quaternion.Euler(targetPitch, 0f, targetTilt);

        // Utilitzem localRotation perquè afecti només a la nau i no arrossegui la càmera o l'entorn pare
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, tiltSpeed * Time.fixedDeltaTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnEnable()
    {
        moveAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
    }
}
