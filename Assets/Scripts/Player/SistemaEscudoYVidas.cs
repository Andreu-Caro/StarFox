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

    private float timerInvulnerabilidad = 0f;
    private CheckpointManager checkpointManager;
    private MoveShip moveShip;
    private LaserShoot laserShoot;

    void Start()
    {
        escudoActual = escudoMaximo;
        vidasActuales = vidasIniciales;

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
        ProcesarChoqueEntorno(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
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
        vidasActuales--;
        Debug.Log($"¡Nave destruida! Vidas restantes: {vidasActuales}");

        // 1. Reinicia mejoras de láser
        if (laserShoot != null)
        {
            laserShoot.ResetUpgrades();
        }

        // 2. Restaura escudo y da 2 segundos de invulnerabilidad al reaparecer
        escudoActual = escudoMaximo;
        timerInvulnerabilidad = 2f;

        if (vidasActuales > 0)
        {
            // 3A. Reaparece en el último checkpoint (Checkpoint_1 o Checkpoint_2)
            if (checkpointManager != null)
            {
                checkpointManager.ReaparecerEnUltimoCheckpoint();
            }
        }
        else
        {
            // 3B. Game Over: reinicia vidas y vuelve al inicio del nivel
            Debug.Log("GAME OVER - Volviendo al inicio");
            vidasActuales = vidasIniciales;

            if (checkpointManager != null)
            {
                checkpointManager.IrAPunto(checkpointManager.punto0Inicio);
            }
        }
    }

    public void RecuperarEscudo(float cantidad)
    {
        escudoActual = Mathf.Min(escudoMaximo, escudoActual + cantidad);
    }

    public void RecargarEscudoCompleto()
    {
        escudoActual = escudoMaximo;
    }
}