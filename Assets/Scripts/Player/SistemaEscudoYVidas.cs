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

    private void OnCollisionEnter(Collision collision)
    {
        ProcesarChoqueEntorno(collision.gameObject);
    }

    private void OnCollisionStay(Collision collision)
    {
        ProcesarChoqueEntorno(collision.gameObject);
    }

    private void ProcesarChoqueEntorno(GameObject objetoChocado)
    {
        if (objetoChocado.CompareTag("Building") || objetoChocado.CompareTag("Obstacle"))
        {
            float danio = danioChoquePorDefecto;

            DanioPorChoque componenteDanio = objetoChocado.GetComponent<DanioPorChoque>();
            if (componenteDanio == null)
                componenteDanio = objetoChocado.GetComponentInParent<DanioPorChoque>();

            if (componenteDanio != null)
                danio = componenteDanio.danioEscudo;

            RecibirDaño(danio);
        }
    }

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

        if (laserShoot != null)
        {
            laserShoot.ResetUpgrades();
        }

        escudoActual = escudoMaximo;
        timerInvulnerabilidad = 2f;

        if (vidasActuales > 0)
        {
            if (checkpointManager != null)
            {
                checkpointManager.ReaparecerEnUltimoCheckpoint();
            }
        }
        else
        {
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