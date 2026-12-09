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

    [Header("Alerta Crítica (<= 25)")]
    public float umbralCritico = 25f;
    public ParticleSystem humoCriticoParticulas;

    [Header("Destrucción y reaparición (añadido por AG)")]
    public float duracionCaidaMuerte = 1.4f;
    public float retardoReaparicion = 2.5f;      // Tiempo entre la explosión y la recarga en el checkpoint
    public GameObject explosionNavePrefab;       // Opcional: p. ej. BigExplosion
    public AudioClip sonidoDestruccion;
    public bool ocultarNaveAlMorir = true;
    public string escenaGameOver = "";           // Opcional: escena a cargar al quedarse sin vidas (vacío = reiniciar el nivel)

    [Header("Quad Crítico (prefab animado por código)")]
    public GameObject prefabQuadCritico;
    public Transform anclaQuadCritico;              // Opcional: si va vacío usa transform de la nave
    public Vector3 offsetLocalQuad = new Vector3(0f, 0f, -1.5f);
    public float escalaMinimaQuad = 1.8f;
    public float escalaMaximaQuad = 4.5f;
    public float velocidadPulsoQuad = 5f;
    public bool rotarQuadEnZ = false;
    public float velocidadRotacionZ = 180f;

    [Header("Frames de Fire Smoke (opcional)")]
    public Texture[] framesFireSmoke;
    public float fpsFramesFireSmoke = 12f;

    private GameObject instanciaQuadCritico;
    private Coroutine rutinaAnimacionQuad;
    private MaterialPropertyBlock mpbFrames;

    private bool humoCriticoActivo = false;

    [Header("Feedback al recibir daño (añadido por AG)")]
    public float intervaloParpadeo = 0.06f;      // La nave parpadea mientras es invulnerable, como en Star Fox
    public float sacudidaPorDanio = 0.012f;      // Sacudida de cámara por punto de daño (25 de daño = 0.3)

    public bool EstaDestruida => destruida;

    // Aviso para música/diálogos: vidas que quedan tras perder una (0 = game over)
    public static System.Action<int> OnVidaPerdida;
    private Coroutine rutinaParpadeo;
    private float ultimoDesvio = -1f;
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

        PrepararHumoCritico();

        ConfigurarHumoCritico(false, limpiar: true);
    }

    private void PrepararHumoCritico()
    {
        if (humoCriticoParticulas == null) return;

        if (!humoCriticoParticulas.gameObject.scene.IsValid())
        {
            humoCriticoParticulas = Instantiate(humoCriticoParticulas, transform);
            humoCriticoParticulas.transform.localPosition = Vector3.zero;
        }
        else if (!humoCriticoParticulas.transform.IsChildOf(transform))
        {
            humoCriticoParticulas.transform.SetParent(transform, false);
            humoCriticoParticulas.transform.localPosition = Vector3.zero;
        }

        Transform actual = humoCriticoParticulas.transform;
        while (actual != null)
        {
            if (!actual.gameObject.activeSelf)
                actual.gameObject.SetActive(true);
            actual = actual.parent;
        }
    }


    void Update()
    {
        if (timerInvulnerabilidad > 0f)
        {
            timerInvulnerabilidad -= Time.deltaTime;
        }
        ActualizarEstadoHumoCritico();
    }

    private void ActualizarEstadoHumoCritico()
    {
        bool debeEcharHumo = !destruida && escudoActual > 0f && escudoActual <= umbralCritico;

        if (debeEcharHumo)
        {
            if (!humoCriticoActivo)
            {
                Debug.Log($"[AlertaCritica] ACTIVANDO crítico. escudoActual={escudoActual}, umbral={umbralCritico}, destruida={destruida}");
                ConfigurarHumoCritico(true, limpiar: false);
                ConfigurarQuadCritico(true);
            }
            else
            {
                if (humoCriticoParticulas != null && !humoCriticoParticulas.isPlaying)
                {
                    Debug.Log($"[AlertaCritica] Humo estaba parado en crítico; reanudando Play(). escudoActual={escudoActual}");
                    humoCriticoParticulas.gameObject.SetActive(true);
                    humoCriticoParticulas.Play();
                }

                if (instanciaQuadCritico == null && prefabQuadCritico != null)
                {
                    Debug.Log($"[AlertaCritica] instanciaQuadCritico era null en crítico; recreando. escudoActual={escudoActual}");
                    ConfigurarQuadCritico(true);
                }
            }
        }
        else if (humoCriticoActivo || instanciaQuadCritico != null || rutinaAnimacionQuad != null)
        {
            Debug.Log($"[AlertaCritica] APAGANDO crítico. motivo -> destruida={destruida}, escudoActual={escudoActual}, umbral={umbralCritico}");
            ConfigurarHumoCritico(false, limpiar: true);
            ConfigurarQuadCritico(false);

        }
    }

    private void ConfigurarHumoCritico(bool activar, bool limpiar)
    {
        humoCriticoActivo = activar;
        if (humoCriticoParticulas == null)
        {
            Debug.LogWarning("[AlertaCritica] humoCriticoParticulas es NULL.");
            return;
        }

        if (activar)
        {
            humoCriticoParticulas.gameObject.SetActive(true);
            if (!humoCriticoParticulas.isPlaying)
                humoCriticoParticulas.Play();
        }
        else
        {
            humoCriticoParticulas.Stop(true, limpiar
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void ConfigurarQuadCritico(bool activar)
    {
        if (activar)
        {
            if (instanciaQuadCritico == null && prefabQuadCritico != null)
            {
                Transform padre = anclaQuadCritico != null ? anclaQuadCritico : transform;
                instanciaQuadCritico = Instantiate(prefabQuadCritico, padre);
                instanciaQuadCritico.transform.localPosition = offsetLocalQuad;
                instanciaQuadCritico.transform.localRotation = Quaternion.identity;
                instanciaQuadCritico.transform.localScale = Vector3.one * escalaMinimaQuad;
                Debug.Log($"[AlertaCritica] Instanciado {instanciaQuadCritico.name} en {padre.name}");
            }

            if (instanciaQuadCritico != null)
            {
                instanciaQuadCritico.SetActive(true);
                if (rutinaAnimacionQuad == null)
                    rutinaAnimacionQuad = StartCoroutine(AnimarQuadCritico());
            }
        }
        else
        {
            if (rutinaAnimacionQuad != null)
            {
                StopCoroutine(rutinaAnimacionQuad);
                rutinaAnimacionQuad = null;
                Debug.Log("[AlertaCritica] Detenida rutinaAnimacionQuad.");
            }

            if (instanciaQuadCritico != null)
            {
                Destroy(instanciaQuadCritico);
                instanciaQuadCritico = null;
                Debug.Log("[AlertaCritica] Destruida instanciaQuadCritico.");
            }
        }
    }

    private IEnumerator AnimarQuadCritico()
    {
        float tiempoFrames = 0f;
        int indiceFrame = 0;

        while (instanciaQuadCritico != null && !destruida && escudoActual > 0f && escudoActual <= umbralCritico)
        {
            Transform padre = anclaQuadCritico != null ? anclaQuadCritico : transform;
            instanciaQuadCritico.transform.SetParent(padre, worldPositionStays: false);
            instanciaQuadCritico.transform.localPosition = offsetLocalQuad;

            float onda = (Mathf.Sin(Time.time * velocidadPulsoQuad) + 1f) * 0.5f;
            float escalaActual = Mathf.Lerp(escalaMinimaQuad, escalaMaximaQuad, onda);
            instanciaQuadCritico.transform.localScale = Vector3.one * escalaActual;

            if (rotarQuadEnZ)
            {
                instanciaQuadCritico.transform.Rotate(0f, 0f, velocidadRotacionZ * Time.deltaTime, Space.Self);
            }

            if (framesFireSmoke != null && framesFireSmoke.Length > 0 && fpsFramesFireSmoke > 0f)
            {
                tiempoFrames += Time.deltaTime * fpsFramesFireSmoke;
                int nuevoIndice = Mathf.FloorToInt(tiempoFrames) % framesFireSmoke.Length;
                if (nuevoIndice != indiceFrame)
                {
                    indiceFrame = nuevoIndice;
                    AplicarFrameFireSmoke(instanciaQuadCritico, framesFireSmoke[indiceFrame]);
                }
            }

            yield return null;
        }

        Debug.Log($"[AlertaCritica] Salió del while de AnimarQuadCritico. destruida={destruida}, escudoActual={escudoActual}");
        rutinaAnimacionQuad = null;
    }

    private void AplicarFrameFireSmoke(GameObject objetivo, Texture frame)
    {
        if (objetivo == null || frame == null) return;
        if (mpbFrames == null) mpbFrames = new MaterialPropertyBlock();

        foreach (Renderer r in objetivo.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpbFrames);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseMap"))
                mpbFrames.SetTexture("_BaseMap", frame);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MainTex"))
                mpbFrames.SetTexture("_MainTex", frame);
            r.SetPropertyBlock(mpbFrames);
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
        Vector3 punto = transform.position;
        Vector3 normalChoque = Vector3.back;
        if (collision.contactCount > 0)
        {
            ContactPoint contacto = collision.GetContact(0);
            Vector3 normal = contacto.normal;
            punto = contacto.point;
            normalChoque = normal;
            if (normal.z >= -0.55f)
            {
                danio *= multiplicadorDanioLateral;
            }
        }

        bool aplicado = RecibirDaño(danio, punto);

        // Chispas rebotando contra la pared (solo cuando el golpe cuenta, no cada frame del roce)
        if (aplicado)
        {
            EfectosVisuales.ChispasDireccionales(punto, normalChoque, EfectosVisuales.ColorChispa, 20, 14f);
            GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.choqueNave : null, punto);
        }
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
        RecibirDaño(cantidad, transform.position);
    }

    // Versión con el punto de impacto, para colocar las chispas. Devuelve true si el daño se ha aplicado.
    public bool RecibirDaño(float cantidad, Vector3 punto)
    {
        if (destruida) return false;

        // Barrel roll: el golpe rebota con chispas metálicas (como en Star Fox) y no hace daño
        if (moveShip != null && moveShip.isRolling)
        {
            if (Time.time - ultimoDesvio > 0.1f)
            {
                EfectosVisuales.Chispas(punto, EfectosVisuales.ColorMetal, 8, 10f, 0.2f);
                GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.desvioTonel : null, punto, 0.8f);
                ultimoDesvio = Time.time;
            }
            return false;
        }

        if (timerInvulnerabilidad > 0f) return false;
        if (moveShip != null && moveShip.isInvulnerable) return false;

        escudoActual -= cantidad;
        timerInvulnerabilidad = invulnerabilidadTrasGolpe;

        // Feedback: chispas + destello en el punto de impacto, sacudida de cámara y parpadeo de la nave
        EfectosVisuales.Chispas(punto, EfectosVisuales.ColorFuego, 14, 10f);
        EfectosVisuales.Destello(punto, EfectosVisuales.ColorFuego, 2.5f, 0.1f);
        EfectosVisuales.Sacudir(Mathf.Clamp(cantidad * sacudidaPorDanio, 0.15f, 0.6f));
        GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.impactoNave : null, punto);
        if (escudoActual > 0f)
        {
            if (rutinaParpadeo != null) StopCoroutine(rutinaParpadeo);
            rutinaParpadeo = StartCoroutine(Parpadeo(invulnerabilidadTrasGolpe));
        }

        Debug.Log($"Impacto (-{cantidad}). Escudo: {Mathf.Max(0, escudoActual)}/{escudoMaximo}");

        if (escudoActual <= 0f)
        {
            escudoActual = 0f;
            PerderVida();
        }
        return true;
    }

    public void RecibirDaño(int cantidad)
    {
        RecibirDaño((float)cantidad, transform.position);
    }

    // La nave parpadea durante la invulnerabilidad tras un golpe
    private IEnumerator Parpadeo(float duracion)
    {
        Renderer[] rs = GetComponentsInChildren<Renderer>();
        bool[] estadoOriginal = new bool[rs.Length];
        for (int i = 0; i < rs.Length; i++) estadoOriginal[i] = rs[i].enabled;

        float t = 0f;
        bool visible = true;
        while (t < duracion && !destruida)
        {
            visible = !visible;
            for (int i = 0; i < rs.Length; i++)
                if (rs[i] != null && estadoOriginal[i]) rs[i].enabled = visible;

            yield return new WaitForSeconds(intervaloParpadeo);
            t += intervaloParpadeo;
        }

        if (!destruida)
            for (int i = 0; i < rs.Length; i++)
                if (rs[i] != null) rs[i].enabled = estadoOriginal[i];

        rutinaParpadeo = null;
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
            moveShip.enabled = false;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (explosionNavePrefab != null)
            Destroy(Instantiate(explosionNavePrefab, transform.position, Quaternion.identity), 5f);

        EfectosVisuales.Explosion(transform.position, 2.5f);
        EfectosVisuales.Sacudir(1f);

        GestorAudio.Sonar(sonidoDestruccion, GestorAudio.Instancia != null ? GestorAudio.Instancia.explosionNave : null, transform.position);
        OnVidaPerdida?.Invoke(vidasActuales);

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