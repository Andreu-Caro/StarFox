using System.Collections;
using UnityEngine;

public class SistemaEscudoYVidas : MonoBehaviour
{
    [Header("Escudo y Vidas")]
    public float escudoMaximo = 100f;
    public float escudoActual;
    public int vidasIniciales = 3;
    public int vidasActuales;

    [Header("Daño por Choque con Entorno")]
    public float danioChoquePorDefecto = 25f;
    [Range(0.1f, 2f)] public float multiplicadorDanioLateral = 1f; // 1 = mismo daño; 0.5 = mitad de daño al rozar con las alas
    public float invulnerabilidadTrasGolpe = 0.8f;

    [Header("Destrucción y reaparición (añadido por AG)")]
    public float duracionCaidaMuerte = 1.4f;
    public float retardoReaparicion = 2.5f;      // Tiempo entre la explosión y la recarga en el checkpoint
    public GameObject explosionNavePrefab;       // Opcional: p. ej. BigExplosion
    public AudioClip sonidoDestruccion;
    public bool ocultarNaveAlMorir = true;
    public string escenaGameOver = "";           // Opcional: escena a cargar al quedarse sin vidas (vacío = reiniciar el nivel)

    public bool EstaDestruida => destruida;
    private bool destruida = false;

    private float timerInvulnerabilidad = 0f;
    private CheckpointManager checkpointManager;
    private MoveShip moveShip;
    private LaserShoot laserShoot;

    void Start()
    {
        escudoActual = escudoMaximo;

        // Las vidas se guardan en EstadoPartida para que sobrevivan a la recarga de la escena
        if (EstadoPartida.vidas < 0)
            EstadoPartida.vidas = vidasIniciales;
        vidasActuales = EstadoPartida.vidas;

        checkpointManager = FindFirstObjectByType<CheckpointManager>();
        moveShip = GetComponent<MoveShip>();
        laserShoot = GetComponent<LaserShoot>();
    }

    void Update()
    {
        if (timerInvulnerabilidad > 0f)
        {
            timerInvulnerabilidad -= Time.deltaTime;
        }
    }

    // Detecta tanto choques frontales como roces laterales con las alas
    private void OnCollisionEnter(Collision collision)
    {
        if (destruida) return;
        ProcesarChoqueEntorno(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (destruida) return;
        ProcesarChoqueEntorno(collision);
    }

    private void ProcesarChoqueEntorno(Collision collision)
    {
        Transform t = collision.transform;
        if (!EsObstaculo(t)) return;

        float danio = danioChoquePorDefecto;

        // Busca DanioPorChoque en el collider golpeado o en su objeto padre
        DanioPorChoque componenteDanio = t.GetComponent<DanioPorChoque>();
        if (componenteDanio == null)
            componenteDanio = t.GetComponentInParent<DanioPorChoque>();

        if (componenteDanio != null)
            danio = componenteDanio.danioEscudo;

        // Comprueba si el impacto es lateral (alas) para aplicar el multiplicador lateral
        if (collision.contactCount > 0)
        {
            Vector3 normal = collision.GetContact(0).normal;
            if (normal.z >= -0.55f)
            {
                danio *= multiplicadorDanioLateral;
            }
        }

        RecibirDaño(danio);
    }

    private bool EsObstaculo(Transform t)
    {
        if (t.CompareTag("Building") || t.CompareTag("Obstacle")) return true;
        if (t.GetComponent<DanioPorChoque>() != null || t.GetComponentInParent<DanioPorChoque>() != null) return true;
        if (t.parent != null && (t.parent.CompareTag("Building") || t.parent.CompareTag("Obstacle"))) return true;
        return false;
    }

    // Compatible con balas enemigas (BalaEnemiga / Enemigo_A) y choques
    public void RecibirDaño(float cantidad)
    {
        if (destruida) return;
        if (timerInvulnerabilidad > 0f) return;
        if (moveShip != null && (moveShip.isInvulnerable || moveShip.isRolling)) return;

        escudoActual -= cantidad;
        timerInvulnerabilidad = invulnerabilidadTrasGolpe;

        Debug.Log($"Impacto (-{cantidad}). Escudo: {Mathf.Max(0, escudoActual)}/{escudoMaximo}");

        if (escudoActual <= 0f)
        {
            escudoActual = 0f;
            PerderVida();
        }
    }

    public void RecibirDaño(int cantidad)
    {
        RecibirDaño((float)cantidad);
    }

    private void PerderVida()
    {
        if (destruida) return;
        destruida = true;

        vidasActuales--;
        EstadoPartida.vidas = vidasActuales;
        Debug.Log($"¡Nave destruida! Vidas restantes: {vidasActuales}");

        // Las mejoras del láser se pierden al morir (además la escena se recarga)
        if (laserShoot != null)
        {
            laserShoot.ResetUpgrades();
        }

        StartCoroutine(SecuenciaDestruccion());
    }

    // Ya no se reinicia al instante: la nave explota, se queda quieta un momento y después
    // se recarga la escena en el último checkpoint (así enemigos y oleadas vuelven a aparecer).
    // AH puede ampliar aquí la animación de muerte (tarjeta de la semana 4).
    private IEnumerator SecuenciaDestruccion()
    {
        
        if (laserShoot != null) laserShoot.enabled = false;
        if (moveShip != null)
        {
            moveShip.StartDeathFall(duracionCaidaMuerte);
            yield return new WaitForSeconds(duracionCaidaMuerte);
            moveShip.StopDeathFall();
            //moveShip.enabled = false;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (explosionNavePrefab != null)
            Destroy(Instantiate(explosionNavePrefab, transform.position, Quaternion.identity), 5f);

        if (sonidoDestruccion != null)
            AudioSource.PlayClipAtPoint(sonidoDestruccion, transform.position);

        if (ocultarNaveAlMorir)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                r.enabled = false;
        }

        yield return new WaitForSeconds(retardoReaparicion);

        if (vidasActuales > 0)
        {
            // Reaparece en el último checkpoint (0 = inicio, 1 o 2)
            if (checkpointManager != null)
                checkpointManager.ReaparecerEnUltimoCheckpoint();
            else
                EstadoPartida.RecargarEnPunto(0);
        }
        else
        {
            // Game Over: vidas al máximo y vuelta al inicio del nivel (o a la escena de Game Over si existe)
            Debug.Log("GAME OVER");
            EstadoPartida.vidas = vidasIniciales;

            GameFlowController flow = FindFirstObjectByType<GameFlowController>();
            if (flow != null)
            {
                flow.MostrarDerrota();
            }
            else
            {
                EstadoPartida.RecargarEnPunto(0);
            }
        }
    }

    public void RecuperarEscudo(float cantidad)
    {
        escudoActual = Mathf.Min(escudoMaximo, escudoActual + cantidad);
    }
}