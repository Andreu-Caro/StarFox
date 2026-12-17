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

    [Header("Efecto Fantasma (Fade)")]
    [Range(0.05f, 0.5f)] public float fadeInRatio = 0.2f;
    [Range(0.05f, 0.5f)] public float fadeOutRatio = 0.3f;
    [Range(0.05f, 1f)] public float maxGhostAlpha = 0.75f;

    [Header("Secuencia de Caída al Morir")]
    public float fallDownSpeed = 10f;
    public float fallForwardMultiplier = 0.25f;
    public float fallLeftRollAngle = 90f;
    public ParticleSystem deathSmokeParticles;

    public bool IsFallingOnDeath { get; private set; }
    public bool CaidaCompletada => caidaTerminada;

    [Header("Motores / Propulsores")]
    public GameObject engineThrusterObject;
    public ParticleSystem engineParticles;
    public Color colorDestelloMotor = new Color(0.4f, 0.7f, 1f);
    public float tamanoDestelloMotor = 2f;

    private bool canStartRoll = true;
    private float lastLeftTapTime = -10f;
    private float currentRollAngleZ = 0f;

    private Collider[] shipColliders;
    private Vector3 velocidadRebote = Vector3.zero;
    private float ultimoReboteFrontal = -10f;
    private float ultimoReboteLateral = -10f;

    private MaterialPropertyBlock ghostMpb;
    private Rigidbody rb;
    private bool caidaTerminada = false;
    private ParpadeoMotor parpadeoMotor;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        shipColliders = GetComponentsInChildren<Collider>();
        ghostMpb = new MaterialPropertyBlock();

        if (shipModel == null)
            shipModel = transform;

        if (barrelRollEffectObject != null)
            barrelRollEffectObject.SetActive(false);

        if (deathSmokeParticles != null && deathSmokeParticles.isPlaying)
            deathSmokeParticles.Stop();

        PrepararMotor();

        if (engineParticles != null && !engineParticles.isPlaying)
            engineParticles.Play();
    }

    private void PrepararMotor()
    {
        if (engineThrusterObject == null) return;

        // Si es un prefab de Assets, lo instanciamos como hijo del modelo (conserva su posición local)
        if (!engineThrusterObject.scene.IsValid())
            engineThrusterObject = Instantiate(engineThrusterObject, shipModel);
        else if (!engineThrusterObject.transform.IsChildOf(shipModel))
            engineThrusterObject.transform.SetParent(shipModel, true);

        engineThrusterObject.SetActive(true);
        parpadeoMotor = engineThrusterObject.GetComponentInChildren<ParpadeoMotor>(true);
    }

    // Ráfaga en el motor: la llama se agranda de golpe y sale un destello
    public void DestelloMotor()
    {
        if (parpadeoMotor != null)
            parpadeoMotor.Destello();

        if (engineThrusterObject != null && engineThrusterObject.activeInHierarchy)
            EfectosVisuales.Destello(engineThrusterObject.transform.position, colorDestelloMotor, tamanoDestelloMotor, 0.12f);
    }

    void Update()
    {
        if (IsFallingOnDeath) return;
        HandleBarrelRollInput();
    }

    public void StartDeathFall(float duration)
    {
        StopAllCoroutines();
        StartCoroutine(DeathFallRoutine(duration));
    }

    private IEnumerator DeathFallRoutine(float duration)
    {
        IsFallingOnDeath = true;
        caidaTerminada = false;
        isRolling = false;
        isInvulnerable = true;
        canStartRoll = false;

        if (barrelRollEffectObject != null)
            barrelRollEffectObject.SetActive(false);

        if (barrelRollParticles != null)
            barrelRollParticles.Stop();

        ActivarHumoCaida();

        if (engineThrusterObject != null)
            engineThrusterObject.SetActive(false);

        if (engineParticles != null)
            engineParticles.Stop();

        Quaternion startRot = shipModel.localRotation;
        Quaternion targetRot = Quaternion.Euler(0f, startRot.eulerAngles.y, fallLeftRollAngle);

        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.05f, duration);
        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            shipModel.localRotation = Quaternion.Slerp(startRot, targetRot, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        shipModel.localRotation = targetRot;
        caidaTerminada = true;
    }

    private void ActivarHumoCaida()
    {
        if (deathSmokeParticles == null)
        {
            return;
        }

        // Si el objeto está en Assets (no en una escena), lo instanciamos en escena
        if (!deathSmokeParticles.gameObject.scene.IsValid())
        {
            ParticleSystem instancia = Instantiate(deathSmokeParticles, shipModel.position, Quaternion.identity);
            instancia.name = deathSmokeParticles.name + "_Runtime";
            deathSmokeParticles = instancia;
        }

        // Asegura que el objeto y sus padres estén activos
        Transform actual = deathSmokeParticles.transform;
        while (actual != null)
        {
            if (!actual.gameObject.activeSelf)
            {
                actual.gameObject.SetActive(true);
            }
            actual = actual.parent;
        }

        deathSmokeParticles.transform.position = shipModel.position;

        var main = deathSmokeParticles.main;
        var emission = deathSmokeParticles.emission;
        var rendererPs = deathSmokeParticles.GetComponent<ParticleSystemRenderer>();

        deathSmokeParticles.Clear(true);
        deathSmokeParticles.Play(true);
    }

    public void StopDeathFall()
    {
        if (deathSmokeParticles != null)
            deathSmokeParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    public void Revive()
    {
        IsFallingOnDeath = false;
        caidaTerminada = false;
        isInvulnerable = false;
        canStartRoll = true;

        if (engineThrusterObject != null)
            engineThrusterObject.SetActive(true);

        if (engineParticles != null && !engineParticles.isPlaying)
            engineParticles.Play();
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

    private float CalcularAlfaFantasma(float t)
    {
        float fIn = Mathf.Clamp(fadeInRatio, 0.05f, 0.45f);
        float fOut = Mathf.Clamp(fadeOutRatio, 0.05f, 0.45f);

        float factor = 1f;
        if (t < fIn)
        {
            factor = Mathf.SmoothStep(0f, 1f, t / fIn);
        }
        else if (t > 1f - fOut)
        {
            float outT = Mathf.Clamp01((t - (1f - fOut)) / fOut);
            factor = Mathf.SmoothStep(1f, 0f, outT);
        }

        if (t <= 0.01f || t >= 0.99f) factor = 0f;

        return Mathf.Clamp01(factor * maxGhostAlpha);
    }

    private void AplicarAlfaFantasma(GameObject targetObj, float alpha)
    {
        if (targetObj == null) return;

        alpha = Mathf.Clamp01(alpha);
        Renderer[] renderers = targetObj.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(ghostMpb);

            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
            {
                Color c = r.sharedMaterial.GetColor("_BaseColor");
                c.a = alpha;
                ghostMpb.SetColor("_BaseColor", c);
            }

            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color"))
            {
                Color c = r.sharedMaterial.GetColor("_Color");
                c.a = alpha;
                ghostMpb.SetColor("_Color", c);
            }

            r.SetPropertyBlock(ghostMpb);
        }
    }

    private IEnumerator LeftBarrelRollRoutine()
    {
        canStartRoll = false;
        isRolling = true;
        isInvulnerable = true;
        currentRollAngleZ = 0f;

        DestelloMotor();

        if (barrelRollEffectObject != null)
        {
            barrelRollEffectObject.SetActive(true);
            AplicarAlfaFantasma(barrelRollEffectObject, 0f);
        }

        if (barrelRollParticles != null)
            barrelRollParticles.Play();

        GameObject vfx = null;
        if (barrelRollVfxPrefab != null)
        {
            vfx = Instantiate(barrelRollVfxPrefab, shipModel.position, shipModel.rotation, shipModel);
            AplicarAlfaFantasma(vfx, 0f);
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

            float alpha = CalcularAlfaFantasma(t);
            AplicarAlfaFantasma(barrelRollEffectObject, alpha);
            if (vfx != null) AplicarAlfaFantasma(vfx, alpha);

            yield return null;
        }

        currentRollAngleZ = 0f;

        float endTilt = -moveAction.ReadValue<Vector2>().x * maxTiltAngle;
        shipModel.localRotation = Quaternion.Euler(0f, 0f, endTilt);

        if (barrelRollEffectObject != null)
        {
            AplicarAlfaFantasma(barrelRollEffectObject, 0f);
            barrelRollEffectObject.SetActive(false);
        }

        if (barrelRollParticles != null)
            barrelRollParticles.Stop();

        isInvulnerable = false;
        isRolling = false;
        canStartRoll = true;
    }

    void FixedUpdate()
    {
        // La nave se mueve solo por código (MovePosition). Si un choque o un obstáculo móvil
        // la empuja, el Rigidbody se queda con esa velocidad y la nave sigue derivando sola
        // (sin rozamiento no se frena nunca). La anulamos en cada paso de física.
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (IsFallingOnDeath)
        {
            if (caidaTerminada) return; // se queda quieta en su sitio

            Vector3 fallMove = (Vector3.forward * (forwardSpeed * fallForwardMultiplier)) + (Vector3.down * fallDownSpeed);
            GetComponent<Rigidbody>().MovePosition(rb.position + fallMove * Time.fixedDeltaTime);
            return;
        }

        Vector3 velocity = Vector3.forward * forwardSpeed;

        Vector2 input = moveAction.ReadValue<Vector2>();

        velocity += input.x * horizontalSpeed * Vector3.right;
        velocity += input.y * verticalSpeed * Vector3.up;

        // Suma el rebote (frontal en -Z y/o lateral en X/Y) y lo amortigua suavemente
        velocity += velocidadRebote;
        velocidadRebote = Vector3.Lerp(velocidadRebote, Vector3.zero, amortiguacionRebote * Time.fixedDeltaTime);

        Vector3 basePos = rb != null ? rb.position : transform.position;
        Vector3 pos = basePos + velocity * Time.fixedDeltaTime;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);

        if (rb != null)
            rb.MovePosition(pos);
        else
            transform.position = pos;

        if (!isRolling)
        {
            float targetTilt = -input.x * maxTiltAngle;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetTilt);

            shipModel.localRotation = Quaternion.Slerp(shipModel.localRotation, targetRotation, tiltSpeed * Time.fixedDeltaTime);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (IsFallingOnDeath) return;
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
        if (IsFallingOnDeath) return;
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