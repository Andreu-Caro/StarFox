using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MoveShip : MonoBehaviour
{
    public float forwardSpeed, horizontalSpeed, verticalSpeed;
    public InputAction moveAction;

    public float maxTiltAngle; // Angle màxim d'inclinació
    public float tiltSpeed;    // Velocitat a la qual s'inclina

    public Transform shipModel; // Model de la nau per inclinar-lo

    public float rollDuration;
    public float doubleTapWindow;
    public bool isRolling;
    public bool isInvulnerable;

    /// Barrel Roll
    public GameObject barrelRollEffectObject; // Objecte BarrelRoll 
    public ParticleSystem barrelRollParticles; // VFX
    public GameObject barrelRollVfxPrefab;    // Prefab VFX
    public AudioSource barrelRollAudioSource;
    public AudioClip barrelRollClip;
    public float barrelRollVolume = 0.8f;

    private bool canStartRoll = true;
    private float lastLeftTapTime = -10f;
    private float currentRollAngleZ = 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (shipModel == null)
            shipModel = transform;

        if (barrelRollEffectObject != null)
            barrelRollEffectObject.SetActive(false);
    }

    void Update()
    {
        HandleBarrelRollInput();
    }

    void HandleBarrelRollInput()
    {
        if (Keyboard.current == null || !canStartRoll || isRolling) return;

        // Doble pulsació a l'esquerra
        bool leftTap =
            Keyboard.current.spaceKey.wasPressedThisFrame;

        if (leftTap)
        {
            if (Time.time - lastLeftTapTime <= doubleTapWindow)
            {
                lastLeftTapTime = -10f;
                StartCoroutine(LeftBarrelRollRoutine());
            }
            else
            {
                lastLeftTapTime = Time.time;
            }
        }
    }

    private IEnumerator LeftBarrelRollRoutine()
    {
        canStartRoll = false;
        isRolling = true;
        isInvulnerable = true;
        currentRollAngleZ = 0f;

        if (barrelRollEffectObject != null)
            barrelRollEffectObject.SetActive(true);

        if (barrelRollParticles != null)
            barrelRollParticles.Play();

        if (barrelRollVfxPrefab != null)
        {
            GameObject vfx = Instantiate(barrelRollVfxPrefab, shipModel.position, shipModel.rotation, shipModel);
            Destroy(vfx, rollDuration + 1.5f);
        }

        if (barrelRollAudioSource != null && barrelRollClip != null)
            barrelRollAudioSource.PlayOneShot(barrelRollClip, barrelRollVolume);

        float duration = rollDuration > 0.05f ? rollDuration : 0.45f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            currentRollAngleZ = Mathf.Lerp(0f, 360f, t);

            float targetTilt = -moveAction.ReadValue<Vector2>().x * maxTiltAngle;
            float targetPitch = moveAction.ReadValue<Vector2>().y * (maxTiltAngle / 2f);
            shipModel.localRotation = Quaternion.Euler(targetPitch, 0f, targetTilt + currentRollAngleZ);
            yield return null;
        }

        currentRollAngleZ = 0f;

        float endTilt = -moveAction.ReadValue<Vector2>().x * maxTiltAngle;
        float endPitch = moveAction.ReadValue<Vector2>().y * (maxTiltAngle / 2f);
        shipModel.localRotation = Quaternion.Euler(endPitch, 0f, endTilt);

        if (barrelRollEffectObject != null)
            barrelRollEffectObject.SetActive(false);

        if (barrelRollParticles != null)
            barrelRollParticles.Stop();

        isInvulnerable = false;
        isRolling = false;
        canStartRoll = true;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        Vector3 velocity = Vector3.forward * forwardSpeed;

        Vector2 input = moveAction.ReadValue<Vector2>();

        velocity += input.x * horizontalSpeed * Vector3.right;
        velocity += input.y * verticalSpeed * Vector3.up;

        Vector3 pos = shipModel.position + velocity * Time.fixedDeltaTime;
        //Limits en X
        if (pos.x > 2.0f)
            pos.x = 2.0f;
        if (pos.x < -2.0f)
            pos.x = -2.0f;
        //Limits en Y
        if (pos.y > 2.0f)
            pos.y = 2.0f;
        if (pos.y < -1.0f)
            pos.y = -1.0f;

        GetComponent<Rigidbody>().MovePosition(pos);

        if (!isRolling)
        {
            float targetTilt = -input.x * maxTiltAngle;
            float targetPitch = input.y * (maxTiltAngle / 2f);
            Quaternion targetRotation = Quaternion.Euler(targetPitch, 0f, targetTilt);

            shipModel.localRotation = Quaternion.Slerp(shipModel.localRotation, targetRotation, tiltSpeed * Time.fixedDeltaTime);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isInvulnerable || isRolling) return;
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
