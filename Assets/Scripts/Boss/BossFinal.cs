using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Jefe final del nivel.
// - Se activa cuando la nave se acerca, entra en escena y (opcionalmente) detiene el raíl.
// - Se mantiene delante de la nave moviéndose en forma de "8" y tiene 3 fases según su vida.
// - Ataques: ráfaga apuntada, abanico, anillo y lanzamiento de esbirros (kamikazes).
// - Mientras le queden partes de blindaje (BossParteDestructible) el núcleo recibe menos daño.
// - Al morir: cadena de explosiones, limpia las balas y carga la escena de victoria/créditos.
public class BossFinal : MonoBehaviour, IDaniable
{
    public enum Estado { Esperando, Entrando, Combate, Muriendo, Derrotado }

    [Header("Vida y fases")]
    public int vidaMaxima = 800;
    [Range(0f, 1f)] public float umbralFase2 = 0.66f;
    [Range(0f, 1f)] public float umbralFase3 = 0.33f;
    public BossParteDestructible[] partesBlindaje;            // Opcional: alas/cañones que protegen el núcleo
    [Range(0f, 1f)] public float multiplicadorDanioConBlindaje = 0.25f;
    public int danioPorContacto = 30;

    [Header("Activación y entrada")]
    public float distanciaActivacion = 80f;      // Distancia en Z a la nave para empezar
    public float distanciaFrente = 45f;          // Distancia a la que se queda delante de la nave
    public float centroX = 0f;
    public float alturaBase = 3f;
    public float duracionEntrada = 3f;
    public bool detenerRailAlActivar = true;     // Para la nave y la cámara en la zona del boss
    public float duracionFrenado = 1.5f;
    public GameObject[] activarAlEmpezar;        // Opcional: barra de vida, muros de la arena...

    [Header("Movimiento en combate")]
    public Transform modelo;                     // Parte visual (para temblores). Si vacío, el propio objeto
    public float amplitudX = 8f;
    public float amplitudY = 3f;
    public float velocidadMovimiento = 0.6f;
    public float suavizado = 3f;
    public float[] multiplicadorVelocidadPorFase = { 1f, 1.4f, 1.9f };
    [Tooltip("Actívalo para jefes que caminan (como Granga): solo gira a izquierda/derecha y no se inclina hacia arriba/abajo")]
    public bool soloGirarEnY = false;

    [Header("Ataques")]
    public GameObject balaPrefab;                // El prefab Red (BalaEnemiga)
    public Transform[] puntosDisparo;            // Si vacío dispara desde el centro
    public float velocidadBala = 35f;
    public int danioBala = 10;
    public float pausaEntreAtaques = 1.8f;
    public float tiempoAviso = 0.45f;            // Parpadeo rojo antes de cada ataque (telegraphing)
    public int balasRafaga = 5;
    public float intervaloRafaga = 0.15f;
    public int balasAbanico = 7;
    public float anguloAbanico = 60f;
    public int balasAnillo = 14;
    public float aperturaAnillo = 14f;           // Ángulo del cono del anillo: el hueco del centro es la salvación
    public GameObject[] esbirrosPrefabs;         // Opcional: Enemy_Kamikaze
    public int esbirrosPorOleada = 2;

    [Header("Feedback")]
    public Material materialFlash;               // Opcional: material blanco/emisivo para el parpadeo
    public Color colorGolpe = Color.white;
    public Color colorAviso = new Color(1f, 0.25f, 0.2f);
    public float duracionFlash = 0.07f;
    public float intensidadTemblor = 0.25f;
    public GameObject vfxImpactoPrefab;
    public GameObject explosionPequenaPrefab;
    public GameObject explosionFinalPrefab;
    public AudioSource audioSource;
    public AudioClip sonidoDisparo;
    public AudioClip sonidoImpacto;
    public AudioClip sonidoCambioFase;
    public AudioClip sonidoExplosion;
    public AudioClip musicaBoss;                 // Opcional: se reproduce al activarse
    public AudioSource musicaNivel;              // Opcional: se para al activarse el boss

    [Header("UI (opcional)")]
    public Slider barraVida;
    public GameObject contenedorBarraVida;

    [Header("Victoria")]
    public float duracionMuerte = 2.5f;
    public float retardoVictoria = 3.5f;
    public GameObject pantallaVictoria;          // Opcional: panel "MISSION COMPLETE"
    public string escenaVictoria = "Creditos";   // Si no existe en Build Profiles, vuelve a la escena 0

    // Eventos para el HUD / música (los puede usar AH sin tocar este script)
    public static System.Action OnBossActivado;
    public static System.Action<float> OnVidaCambiada;   // 0..1
    public static System.Action OnBossDerrotado;
    public static System.Action<int> OnFaseCambiada;     // 2 o 3
    public static System.Action OnParteDestruida;

    public Estado EstadoActual => estado;
    public int Fase => fase;
    public bool PuedeRecibirDanio => estado == Estado.Combate && !invulnerable;

    private Estado estado = Estado.Esperando;
    private int vida;
    private int fase = 1;
    private bool invulnerable = false;
    private Transform jugador;
    private SistemaEscudoYVidas saludJugador;
    private float tiempoMovimiento = 0f;
    private float ultimoSonidoImpacto = -1f;

    private Renderer[] renderers;
    private Material[][] materialesOriginales;
    private MaterialPropertyBlock mpb;
    private Coroutine flashActual;
    private Coroutine rutinaAtaques;
    private Vector3 posLocalModelo;

    void Awake()
    {
        vida = vidaMaxima;
        if (modelo == null) modelo = transform;
        posLocalModelo = modelo.localPosition;

        // El boss y sus partes usan colliders trigger: así la nave no se queda "empujada" contra él
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.isTrigger = true;

        renderers = GetComponentsInChildren<Renderer>();
        materialesOriginales = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++)
            materialesOriginales[i] = renderers[i].sharedMaterials;
        mpb = new MaterialPropertyBlock();

        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        if (activarAlEmpezar != null)
            foreach (GameObject g in activarAlEmpezar)
                if (g != null) g.SetActive(false);

        if (contenedorBarraVida != null) contenedorBarraVida.SetActive(false);
        if (pantallaVictoria != null) pantallaVictoria.SetActive(false);
    }

    void Start()
    {
        saludJugador = FindFirstObjectByType<SistemaEscudoYVidas>();
        if (saludJugador != null) jugador = saludJugador.transform;

        OrganizarPartes();
    }

    // Las partes sin collider no se pueden golpear, así que nunca se romperían y el núcleo recibiría
    // siempre el daño reducido. Las unimos a la parte con collider más cercana para que salgan con ella.
    private void OrganizarPartes()
    {
        if (partesBlindaje == null) return;

        System.Collections.Generic.List<BossParteDestructible> conCollider = new System.Collections.Generic.List<BossParteDestructible>();
        System.Collections.Generic.List<BossParteDestructible> sinCollider = new System.Collections.Generic.List<BossParteDestructible>();

        foreach (BossParteDestructible p in partesBlindaje)
        {
            if (p == null) continue;
            p.boss = this;
            if (p.TieneCollider) conCollider.Add(p); else sinCollider.Add(p);
        }

        foreach (BossParteDestructible suelta in sinCollider)
        {
            BossParteDestructible mejor = null;
            float mejorDist = float.MaxValue;
            Vector3 c = suelta.CentroVisual();

            foreach (BossParteDestructible p in conCollider)
            {
                float d = Vector3.Distance(c, p.GetComponentInChildren<Collider>().bounds.center);
                if (d < mejorDist) { mejorDist = d; mejor = p; }
            }

            if (mejor != null)
            {
                mejor.AgregarPieza(suelta.gameObject);
            }
            else
            {
                Debug.LogWarning($"Boss: la parte '{suelta.name}' no tiene collider y no se puede golpear.");
            }
            Destroy(suelta);
        }

        partesBlindaje = conCollider.ToArray();
    }

    void Update()
    {
        if (jugador == null) return;

        switch (estado)
        {
            case Estado.Esperando:
                if (transform.position.z - jugador.position.z <= distanciaActivacion)
                    StartCoroutine(Entrada());
                break;

            case Estado.Combate:
                MoverEnCombate();
                MirarAlJugador();
                break;
        }
    }

    // ---------------------------------------------------------------- Entrada

    private IEnumerator Entrada()
    {
        estado = Estado.Entrando;

        if (activarAlEmpezar != null)
            foreach (GameObject g in activarAlEmpezar)
                if (g != null) g.SetActive(true);

        if (contenedorBarraVida != null) contenedorBarraVida.SetActive(true);
        ActualizarUI();

        if (musicaNivel != null) musicaNivel.Stop();
        // Si hay GestorAudio en la escena, él se encarga de la música del boss (con fundido)
        if (musicaBoss != null && GestorAudio.Instancia == null)
        {
            AudioSource musica = gameObject.AddComponent<AudioSource>();
            musica.clip = musicaBoss;
            musica.loop = true;
            musica.volume = 0.6f;
            musica.Play();
        }

        OnBossActivado?.Invoke();

        if (detenerRailAlActivar)
            StartCoroutine(FrenarRail());

        // Vuela desde su posición inicial hasta su sitio delante de la nave
        Vector3 inicio = transform.position;
        float t = 0f;
        while (t < duracionEntrada)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duracionEntrada);
            transform.position = Vector3.Lerp(inicio, PosicionObjetivo(), k);
            MirarAlJugador();
            yield return null;
        }

        // Aterriza / se planta delante: temblor y polvo
        EfectosVisuales.Sacudir(0.5f);
        EfectosVisuales.ChispasDireccionales(transform.position, Vector3.up, EfectosVisuales.ColorMetal, 30, 10f);

        estado = Estado.Combate;
        rutinaAtaques = StartCoroutine(BucleAtaques());
    }

    // Frena poco a poco el avance de la nave y del FollowTarget de la cámara
    private IEnumerator FrenarRail()
    {
        MoveShip nave = jugador.GetComponent<MoveShip>();
        PlayerFollow[] seguidores = FindObjectsByType<PlayerFollow>(FindObjectsSortMode.None);

        float velNave = nave != null ? nave.forwardSpeed : 0f;
        float[] velSeg = new float[seguidores.Length];
        for (int i = 0; i < seguidores.Length; i++) velSeg[i] = seguidores[i].forwardSpeed;

        float t = 0f;
        while (t < duracionFrenado)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / duracionFrenado);
            if (nave != null) nave.forwardSpeed = velNave * k;
            for (int i = 0; i < seguidores.Length; i++)
                if (seguidores[i] != null) seguidores[i].forwardSpeed = velSeg[i] * k;
            yield return null;
        }
    }

    // ---------------------------------------------------------------- Movimiento

    private Vector3 PosicionObjetivo()
    {
        float x = centroX + Mathf.Sin(tiempoMovimiento) * amplitudX;
        float y = alturaBase + Mathf.Sin(tiempoMovimiento * 2f) * amplitudY; // Trayectoria en forma de 8
        return new Vector3(x, y, jugador.position.z + distanciaFrente);
    }

    private void MoverEnCombate()
    {
        float mult = multiplicadorVelocidadPorFase.Length >= fase ? multiplicadorVelocidadPorFase[fase - 1] : 1f;
        tiempoMovimiento += Time.deltaTime * velocidadMovimiento * mult;
        transform.position = Vector3.Lerp(transform.position, PosicionObjetivo(), suavizado * Time.deltaTime);
    }

    private void MirarAlJugador()
    {
        Vector3 dir = jugador.position - transform.position;
        if (soloGirarEnY) dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 4f * Time.deltaTime);
    }

    // ---------------------------------------------------------------- Ataques

    private IEnumerator BucleAtaques()
    {
        yield return new WaitForSeconds(0.8f);
        int contador = 0;

        while (estado == Estado.Combate)
        {
            // Aviso visual antes de atacar para que el jugador pueda reaccionar
            yield return Parpadear(colorAviso, tiempoAviso, 3);
            if (estado != Estado.Combate) yield break;

            int ataque = ElegirAtaque(contador++);
            switch (ataque)
            {
                case 0: yield return Rafaga(fase >= 3 ? balasRafaga * 2 : balasRafaga); break;
                case 1: Abanico(); break;
                case 2: Anillo(); break;
                case 3: LanzarEsbirros(); break;
            }

            float mult = multiplicadorVelocidadPorFase.Length >= fase ? multiplicadorVelocidadPorFase[fase - 1] : 1f;
            yield return new WaitForSeconds(pausaEntreAtaques / mult);
        }
    }

    // Fase 1: ráfaga y abanico. Fase 2: + anillo. Fase 3: + esbirros y ráfagas dobles.
    private int ElegirAtaque(int n)
    {
        switch (fase)
        {
            case 1: return n % 2;                                   // 0,1,0,1...
            case 2: return n % 3;                                   // 0,1,2...
            default:
                int[] ciclo = { 0, 2, 1, 3 };
                int a = ciclo[n % ciclo.Length];
                return (a == 3 && (esbirrosPrefabs == null || esbirrosPrefabs.Length == 0)) ? 1 : a;
        }
    }

    private IEnumerator Rafaga(int numero)
    {
        for (int i = 0; i < numero && estado == Estado.Combate; i++)
        {
            Transform origen = PuntoDisparo(i);
            Disparar(origen.position, (BalaEnemiga.CentroJugador() - origen.position).normalized);
            yield return new WaitForSeconds(intervaloRafaga);
        }
    }

    private void Abanico()
    {
        Transform origen = PuntoDisparo(0);
        Vector3 dirBase = (BalaEnemiga.CentroJugador() - origen.position).normalized;

        for (int i = 0; i < balasAbanico; i++)
        {
            float t = balasAbanico > 1 ? (float)i / (balasAbanico - 1) : 0.5f;
            float angulo = Mathf.Lerp(-anguloAbanico * 0.5f, anguloAbanico * 0.5f, t);
            Disparar(origen.position, Quaternion.AngleAxis(angulo, Vector3.up) * dirBase);
        }
    }

    private void Anillo()
    {
        Transform origen = PuntoDisparo(0);
        Vector3 dirBase = (BalaEnemiga.CentroJugador() - origen.position).normalized;
        Vector3 perpendicular = Vector3.Cross(dirBase, Vector3.up).normalized;
        if (perpendicular.sqrMagnitude < 0.01f) perpendicular = Vector3.right;

        for (int i = 0; i < balasAnillo; i++)
        {
            float giro = 360f * i / balasAnillo;
            Vector3 inclinada = Quaternion.AngleAxis(aperturaAnillo, perpendicular) * dirBase;
            Disparar(origen.position, Quaternion.AngleAxis(giro, dirBase) * inclinada);
        }
    }

    private void LanzarEsbirros()
    {
        if (esbirrosPrefabs == null || esbirrosPrefabs.Length == 0) return;

        for (int i = 0; i < esbirrosPorOleada; i++)
        {
            GameObject prefab = esbirrosPrefabs[Random.Range(0, esbirrosPrefabs.Length)];
            if (prefab == null) continue;

            Vector3 offset = new Vector3((i % 2 == 0 ? -1f : 1f) * (4f + 2f * i), Random.Range(-1f, 2f), 5f);
            Instantiate(prefab, transform.position + offset, Quaternion.identity);
        }

        if (explosionPequenaPrefab != null)
            Destroy(Instantiate(explosionPequenaPrefab, transform.position, Quaternion.identity), 3f);
    }

    private void Disparar(Vector3 origen, Vector3 direccion)
    {
        if (balaPrefab == null) return;

        GameObject bala = Instantiate(balaPrefab, origen, Quaternion.LookRotation(direccion));
        BalaEnemiga be = bala.GetComponent<BalaEnemiga>();
        if (be != null)
        {
            be.velocidad = velocidadBala;
            be.danio = danioBala;
            be.autoApuntar = false;   // Respeta la dirección del patrón (abanico, anillo...)
        }

        SonarBoss(sonidoDisparo, GestorAudio.Instancia != null ? GestorAudio.Instancia.bossDisparo : null, 0.6f);
    }

    private Transform PuntoDisparo(int i)
    {
        if (puntosDisparo == null || puntosDisparo.Length == 0) return transform;
        Transform p = puntosDisparo[i % puntosDisparo.Length];
        return p != null ? p : transform;
    }

    // ---------------------------------------------------------------- Daño

    public void RecibirDanio(int cantidad)
    {
        if (!PuedeRecibirDanio) return;

        if (QuedaBlindaje())
            cantidad = Mathf.Max(1, Mathf.RoundToInt(cantidad * multiplicadorDanioConBlindaje));

        AplicarDanio(cantidad, CentroCuerpo() + Random.insideUnitSphere * 2f);
    }

    // Lo usan las partes al ser destruidas para quitar un trozo de vida al núcleo
    public void DanioDirecto(int cantidad, Vector3 punto)
    {
        if (estado != Estado.Combate) return;
        AplicarDanio(cantidad, punto);
    }

    private void AplicarDanio(int cantidad, Vector3 punto)
    {
        vida -= cantidad;
        ActualizarUI();
        Golpeado(punto);

        if (vida <= 0)
        {
            vida = 0;
            StartCoroutine(Morir());
            return;
        }

        float porcentaje = (float)vida / vidaMaxima;
        if (fase == 1 && porcentaje <= umbralFase2) StartCoroutine(CambiarFase(2));
        else if (fase == 2 && porcentaje <= umbralFase3) StartCoroutine(CambiarFase(3));
    }

    public void Golpeado(Vector3 punto)
    {
        EfectosVisuales.Chispas(punto, EfectosVisuales.ColorChispa, 8, 12f);

        if (flashActual == null) flashActual = StartCoroutine(Parpadear(colorGolpe, duracionFlash, 1));

        if (vfxImpactoPrefab != null)
            Destroy(Instantiate(vfxImpactoPrefab, punto, Quaternion.identity), 2f);

        if (Time.time - ultimoSonidoImpacto > 0.06f)
        {
            SonarBoss(sonidoImpacto, GestorAudio.Instancia != null ? GestorAudio.Instancia.bossImpacto : null, 0.7f);
            ultimoSonidoImpacto = Time.time;
        }
    }

    private bool QuedaBlindaje()
    {
        if (partesBlindaje == null) return false;
        foreach (BossParteDestructible p in partesBlindaje)
            if (p != null && !p.Destruida) return true;
        return false;
    }

    public void ParteDestruida(BossParteDestructible parte)
    {
        OnParteDestruida?.Invoke();
        SonarBoss(sonidoExplosion, GestorAudio.Instancia != null ? GestorAudio.Instancia.bossExplosion : null, 0.8f);
    }

    private IEnumerator CambiarFase(int nuevaFase)
    {
        fase = nuevaFase;
        invulnerable = true;
        OnFaseCambiada?.Invoke(fase);

        SonarBoss(sonidoCambioFase, GestorAudio.Instancia != null ? GestorAudio.Instancia.bossCambioFase : null, 1f);

        if (explosionPequenaPrefab != null)
            Destroy(Instantiate(explosionPequenaPrefab, transform.position, Quaternion.identity), 3f);

        EfectosVisuales.Explosion(CentroCuerpo(), 1.5f);
        EfectosVisuales.Sacudir(0.4f);

        yield return Parpadear(colorAviso, 0.8f, 6);
        invulnerable = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (estado != Estado.Combate && estado != Estado.Entrando) return;

        SistemaEscudoYVidas s = other.GetComponentInParent<SistemaEscudoYVidas>();
        if (s != null) s.RecibirDaño(danioPorContacto);
    }

    // ---------------------------------------------------------------- Muerte y victoria

    private IEnumerator Morir()
    {
        estado = Estado.Muriendo;
        if (rutinaAtaques != null) StopCoroutine(rutinaAtaques);

        // Elimina las balas que queden en pantalla para que el jugador no muera después de ganar
        foreach (BalaEnemiga b in FindObjectsByType<BalaEnemiga>(FindObjectsSortMode.None))
            Destroy(b.gameObject);

        // La partida está ganada: la nave ya no puede recibir daño...
        if (saludJugador != null) saludJugador.invencible = true;

        // ...y los enemigos que queden (p. ej. los kamikazes de la fase 3) explotan sin contar como hits
        foreach (MonoBehaviour e in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (e is EnemigoA || e is EnemigoKamikaze || e is EnemigoTorreta)
            {
                if (e.enabled && e.gameObject.activeInHierarchy)
                    AnimacionMuerteEnemigo.Iniciar(e.gameObject, AnimacionMuerteEnemigo.Tipo.Inmediata, null, null);
            }
        }

        // Cadena de explosiones mientras tiembla
        float t = 0f;
        float siguienteExplosion = 0f;
        while (t < duracionMuerte)
        {
            t += Time.deltaTime;
            modelo.localPosition = posLocalModelo + Random.insideUnitSphere * intensidadTemblor * 2f;

            if (t >= siguienteExplosion)
            {
                siguienteExplosion = t + 0.22f;
                Vector3 p = CentroCuerpo() + Random.insideUnitSphere * 5f;
                EfectosVisuales.Explosion(p, 1.2f);
                EfectosVisuales.Sacudir(0.25f);
                if (explosionPequenaPrefab != null)
                    Destroy(Instantiate(explosionPequenaPrefab, p, Quaternion.identity), 3f);
                SonarBoss(sonidoExplosion, GestorAudio.Instancia != null ? GestorAudio.Instancia.bossExplosion : null, 0.5f);
                StartCoroutine(Parpadear(colorGolpe, 0.06f, 1));
            }
            yield return null;
        }

        // Explosión final y desaparición del boss
        if (explosionFinalPrefab != null)
            Destroy(Instantiate(explosionFinalPrefab, CentroCuerpo(), Quaternion.identity), 6f);

        EfectosVisuales.Destello(CentroCuerpo(), Color.white, 40f, 0.4f);
        EfectosVisuales.Explosion(CentroCuerpo(), 4f);
        EfectosVisuales.Sacudir(1f);
        if (sonidoExplosion != null)
            SonarBoss(sonidoExplosion, null, 1f);
        else
            SonarBoss(null, GestorAudio.Instancia != null ? GestorAudio.Instancia.bossExplosion : null, 1f);

        foreach (Renderer r in renderers) if (r != null) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (contenedorBarraVida != null) contenedorBarraVida.SetActive(false);

        estado = Estado.Derrotado;
        OnBossDerrotado?.Invoke();

        yield return new WaitForSeconds(1f);
        // Si hay pantalla de resultados, el panel de victoria lo abre ella al terminar (no aquí)
        if (pantallaVictoria != null && PantallaResultados.Instancia == null) pantallaVictoria.SetActive(true);

        yield return new WaitForSeconds(retardoVictoria);

        // Partida terminada: usamos el panel de fin de partida de GameFlowController si está en la escena;
        // si no, cargamos la escena de créditos (o la escena 0, que debería ser el menú)
        EstadoPartida.NuevaPartida();

        GameFlowController flow = FindFirstObjectByType<GameFlowController>();
        System.Action mostrarVictoria = () =>
        {
            if (flow != null)
                flow.MostrarVictoria();
            else if (!EstadoPartida.CargarEscenaSiExiste(escenaVictoria))
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        };

        // Primero la pantalla de resultados (enemigos derribados y medalla) y después el panel de victoria
        if (PantallaResultados.Instancia != null)
            PantallaResultados.Instancia.Mostrar(mostrarVictoria);
        else
            mostrarVictoria();
    }

    // ---------------------------------------------------------------- Utilidades visuales

    // Sonido del boss: usa su AudioSource si lo tiene; si no, el GestorAudio (con el clip propio o el de por defecto)
    private void SonarBoss(AudioClip propio, AudioClip porDefecto, float volumen)
    {
        if (audioSource != null && propio != null)
            audioSource.PlayOneShot(propio, volumen);
        else
            GestorAudio.Sonar(propio, porDefecto, transform.position, volumen);
    }

    // Centro del cuerpo (el pivote de Granga está en los pies): usamos el collider del núcleo
    private Vector3 CentroCuerpo()
    {
        Collider c = GetComponent<Collider>();
        return (c != null && c.enabled) ? c.bounds.center : transform.position;
    }

    private void ActualizarUI()
    {
        float p = vidaMaxima > 0 ? (float)vida / vidaMaxima : 0f;
        if (barraVida != null) barraVida.value = p;
        OnVidaCambiada?.Invoke(p);
    }

    // Parpadeo de color (golpe = blanco, aviso = rojo) con un pequeño temblor del modelo
    private IEnumerator Parpadear(Color color, float duracionTotal, int veces)
    {
        float porVez = duracionTotal / Mathf.Max(1, veces * 2);

        for (int v = 0; v < veces; v++)
        {
            AplicarColor(color, true);
            modelo.localPosition = posLocalModelo + Random.insideUnitSphere * intensidadTemblor;
            yield return new WaitForSeconds(porVez);

            AplicarColor(color, false);
            modelo.localPosition = posLocalModelo;
            yield return new WaitForSeconds(porVez);
        }

        flashActual = null;
    }

    private void AplicarColor(Color color, bool activo)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            if (materialFlash != null)
            {
                if (activo)
                {
                    Material[] mats = new Material[materialesOriginales[i].Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = materialFlash;
                    r.sharedMaterials = mats;
                }
                else
                {
                    r.sharedMaterials = materialesOriginales[i];
                }
            }
            else
            {
                // Sin material de flash: teñimos el color base (URP Lit usa _BaseColor, Built-in usa _Color)
                if (activo)
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", color);
                    mpb.SetColor("_Color", color);
                    r.SetPropertyBlock(mpb);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
        }
    }
}
