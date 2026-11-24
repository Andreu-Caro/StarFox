using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class MoveShip : MonoBehaviour
{
    public float forwardSpeed, horizontalSpeed, verticalSpeed;
    public InputAction moveAction;

    [Header("Límites de Movimiento")]
    public float minX = -4.0f;
    public float maxX = 4.0f;
    public float minY = -1.0f;
    public float maxY = 2.0f;

    [Header("Rebote al Chocar")]
    public float fuerzaReboteFrontal = 26f; // Retroceso hacia atrás antes de atravesar (debe superar forwardSpeed)
    public float fuerzaReboteLateral = 16f; // Empuje hacia fuera al chocar con las alas
    public float amortiguacionRebote = 7f;  // Rapidez con la que se disipa el rebote

    public float maxTiltAngle = 15f; // Inclinación lateral suave
    public float tiltSpeed = 8f;

    public Transform shipModel;

    public float rollDuration;
    public float doubleTapWindow;
    public bool isRolling;
    public bool isInvulnerable;

    /// Barrel Roll
    public GameObject barrelRollEffectObject;
    public ParticleSystem barrelRollParticles;
    public GameObject barrelRollVfxPrefab;
    public AudioSource barrelRollAudioSource;
    public AudioClip barrelRollClip;
    public float barrelRollVolume = 0.8f;

    private bool canStartRoll = true;
    private float lastLeftTapTime = -10f;
    private float currentRollAngleZ = 0f;

    private Collider[] shipColliders;
    private Vector3 velocidadRebote = Vector3.zero;
    private float ultimoReboteFrontal = -10f;
    private float ultimoReboteLateral = -10f;

    void Start()
    {
        shipColliders = GetComponentsInChildren<Collider>();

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

        bool leftTap = Keyboard.current.spaceKey.wasPressedThisFrame;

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
            shipModel.localRotation = Quaternion.Euler(0f, 0f, targetTilt + currentRollAngleZ);
            yield return null;
        }

        currentRollAngleZ = 0f;

        float endTilt = -moveAction.ReadValue<Vector2>().x * maxTiltAngle;
        shipModel.localRotation = Quaternion.Euler(0f, 0f, endTilt);

        if (barrelRollEffectObject != null)
            barrelRollEffectObject.SetActive(false);

        if (barrelRollParticles != null)
            barrelRollParticles.Stop();

        isInvulnerable = false;
        isRolling = false;
        canStartRoll = true;
    }

    void FixedUpdate()
    {
        Vector3 velocity = Vector3.forward * forwardSpeed;

        Vector2 input = moveAction.ReadValue<Vector2>();

        velocity += input.x * horizontalSpeed * Vector3.right;
        velocity += input.y * verticalSpeed * Vector3.up;

        // Suma el rebote (frontal en -Z y/o lateral en X/Y) y lo amortigua suavemente
        velocity += velocidadRebote;
        velocidadRebote = Vector3.Lerp(velocidadRebote, Vector3.zero, amortiguacionRebote * Time.fixedDeltaTime);

        Vector3 pos = shipModel.position + velocity * Time.fixedDeltaTime;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);

        GetComponent<Rigidbody>().MovePosition(pos);

        if (!isRolling)
        {
            float targetTilt = -input.x * maxTiltAngle;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetTilt);

            shipModel.localRotation = Quaternion.Slerp(shipModel.localRotation, targetRotation, tiltSpeed * Time.fixedDeltaTime);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!EsObstaculo(collision.transform) || collision.contactCount == 0) return;

        Vector3 normal = collision.GetContact(0).normal;

        // 1. CHOQUE FRONTAL: rebote hacia atrás + desactivar colisión para atravesar el edificio
        if (normal.z < -0.55f)
        {
            AtravesarEdificio(collision.collider);

            if (Time.time - ultimoReboteFrontal >= 0.4f)
            {
                velocidadRebote = new Vector3(
                    normal.x * (fuerzaReboteLateral * 0.5f),
                    normal.y * (fuerzaReboteLateral * 0.5f),
                    -fuerzaReboteFrontal
                );
                ultimoReboteFrontal = Time.time;
            }
        }
        // 2. CHOQUE LATERAL / CON LAS ALAS: rebote hacia el lado opuesto manteniendo la pared sólida
        else if (Time.time - ultimoReboteLateral >= 0.15f)
        {
            velocidadRebote.x = normal.x * fuerzaReboteLateral;
            velocidadRebote.y = normal.y * fuerzaReboteLateral;
            ultimoReboteLateral = Time.time;
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        // Evita que las alas se queden rozando/pegadas si el jugador sigue pulsando hacia la pared
        if (!EsObstaculo(collision.transform) || collision.contactCount == 0) return;

        Vector3 normal = collision.GetContact(0).normal;
        if (normal.z >= -0.55f)
        {
            velocidadRebote.x = normal.x * (fuerzaReboteLateral * 0.7f);
            velocidadRebote.y = normal.y * (fuerzaReboteLateral * 0.7f);
        }
    }

    private void AtravesarEdificio(Collider obstaculoCollider)
    {
        if (obstaculoCollider == null || shipColliders == null) return;

        // Si el edificio tiene varios colliders hijos bajo el mismo DanioPorChoque, los ignora todos para atravesarlo entero
        DanioPorChoque raizEdificio = obstaculoCollider.GetComponentInParent<DanioPorChoque>();
        Collider[] collidersEdificio = raizEdificio != null
            ? raizEdificio.GetComponentsInChildren<Collider>()
            : new Collider[] { obstaculoCollider };

        foreach (Collider colNave in shipColliders)
        {
            if (colNave == null || !colNave.enabled) continue;

            foreach (Collider colEdificio in collidersEdificio)
            {
                if (colEdificio != null && colEdificio.enabled)
                    Physics.IgnoreCollision(colNave, colEdificio, true);
            }
        }

        StartCoroutine(ReactivarColisionesTrasPasar(collidersEdificio, 2.5f));
    }

    private IEnumerator ReactivarColisionesTrasPasar(Collider[] collidersEdificio, float retraso)
    {
        yield return new WaitForSeconds(retraso);

        if (shipColliders == null || collidersEdificio == null) yield break;

        foreach (Collider colNave in shipColliders)
        {
            if (colNave == null || !colNave.enabled) continue;

            foreach (Collider colEdificio in collidersEdificio)
            {
                if (colEdificio != null && colEdificio.enabled)
                    Physics.IgnoreCollision(colNave, colEdificio, false);
            }
        }
    }

    private bool EsObstaculo(Transform t)
    {
        if (t.CompareTag("Building") || t.CompareTag("Obstacle")) return true;
        if (t.GetComponent<DanioPorChoque>() != null || t.GetComponentInParent<DanioPorChoque>() != null) return true;
        if (t.parent != null && (t.parent.CompareTag("Building") || t.parent.CompareTag("Obstacle"))) return true;
        return false;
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