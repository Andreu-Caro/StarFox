using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Compañeros de escuadrilla (Falco, Peppy y Slippy) que vuelan en formación junto a la nave.
//
// MONTAJE: añadir este componente al prefab "Managers". No hace falta nada más:
// las naves de los compañeros se crean al empezar copiando el modelo de la nave del jugador.
//
// - Vuelan en formación, se inclinan al girar y suben por encima de los edificios.
// - Disparan de vez en cuando a los enemigos, pero NUNCA los rematan: el derribo
//   (y el hit del marcador) siempre es del jugador.
// - Si el jugador les dispara, se quejan.
// - Evento de rescate: al pasar zRescate, un enemigo persigue a un compañero. Si el jugador
//   lo derriba a tiempo, el compañero le da las gracias; si no, se retira a reparar la nave
//   y no vuelve en lo que queda de partida (se guarda en los checkpoints como los hits).
// - En el boss se abren hacia los lados y al ganar hacen un tonel y se van volando.
public class Escuadrilla : MonoBehaviour
{
    [System.Serializable]
    public class DatosCompanero
    {
        public string nombre = "Falco";              // Debe coincidir con un personaje de SistemaDialogos
        public bool activo = true;
        public Color color = Color.blue;
        public Vector3 posicionFormacion = new Vector3(-8f, 2f, 5f);   // Respecto a la nave (Z+ = delante)
        public Vector3 posicionBoss = new Vector3(-13f, 4f, 4f);       // Durante el combate contra el boss
        [TextArea(1, 2)] public string quejaFuegoAmigo = "¡Eh! ¡Que estoy de tu lado!";

        public DatosCompanero() { }
        public DatosCompanero(string n, Color c, Vector3 formacion, Vector3 boss, string queja)
        {
            nombre = n; color = c; posicionFormacion = formacion; posicionBoss = boss; quejaFuegoAmigo = queja;
        }
    }

    public static Escuadrilla Instancia { get; private set; }

    [Header("Compañeros")]
    public DatosCompanero[] companeros =
    {
        new DatosCompanero("Falco",  new Color(0.2f, 0.6f, 1f),     new Vector3(-8f, 2f, 6f),   new Vector3(-14f, 5f, 4f), "¡Eh, Fox! ¿A quién crees que estás apuntando?"),
        new DatosCompanero("Peppy",  new Color(0.9f, 0.15f, 0.15f), new Vector3(8f, 1.5f, 4f),  new Vector3(14f, 4f, 4f),  "¡Cuidado, Fox! Dispara a los enemigos, no a mí."),
        new DatosCompanero("Slippy", new Color(0.2f, 0.85f, 0.25f), new Vector3(3f, 4.5f, 11f), new Vector3(0f, 9f, 2f),   "¡Ay! ¡Fox, que soy yo!"),
    };

    [Header("Modelo")]
    [Tooltip("Vacío = copia el modelo de la nave del jugador. Si pones otro (p. ej. Models/ship.fbx), ajusta Escala Modelo.")]
    public GameObject modeloNave;
    public float escalaModelo = 1f;
    [Range(0f, 1f)] public float intensidadTinte = 0.35f;   // Cuánto se tiñe la nave del color del compañero
    public bool estelaMotor = true;
    public float anchoEstela = 0.35f;

    [Header("Vuelo")]
    public float suavizado = 0.55f;               // Segundos que tardan en recolocarse (más = más perezosos)
    public float amplitudBalanceo = 1.2f;         // Vaivén suave para que no parezcan pegados a la nave
    public float limiteX = 19f;
    public float alturaMinima = 0.5f;
    public float alturaMaxima = 16f;
    public float distanciaEsquivar = 30f;         // Miran esta distancia hacia delante para saltar edificios
    public float margenSobreEdificios = 3f;
    public float inclinacionMaxima = 40f;
    public bool entradaDesdeAtras = true;         // Al empezar te adelantan desde detrás de la cámara
    public bool tonelesAleatorios = true;

    [Header("Disparo de apoyo")]
    public bool disparar = true;
    public Vector2 cadenciaDisparo = new Vector2(1.8f, 4f);   // Segundos entre disparos (mín, máx)
    public float alcanceDisparo = 90f;
    [Range(0f, 1f)] public float punteria = 0.55f;
    [Tooltip("Daño por acierto. Nunca rematan: si el disparo mataría al enemigo, solo lo roza.")]
    public int danioDisparo = 10;
    public Color colorLaser = new Color(0.45f, 1f, 0.45f);
    public AudioClip sonidoDisparo;               // Vacío = el láser normal de la nave
    [Range(0f, 1f)] public float volumenDisparo = 0.2f;

    [Header("Rescate (compañero perseguido)")]
    public bool eventoRescate = true;
    public string companeroEnApuros = "Slippy";
    public float zRescate = 1250f;                // Z de la nave a la que empieza la persecución
    [Tooltip("Prefab de enemigo que persigue al compañero (p. ej. Enemy_A). Sin prefab no hay evento.")]
    public GameObject prefabPerseguidor;
    [Tooltip("Actívalo si el modelo del enemigo mira hacia -Z (hacia la nave), como Enemy_A.")]
    public bool modeloPerseguidorMiraAtras = true;
    [Tooltip("Giro extra del enemigo perseguidor en grados (X = cabeceo, Y = giro, Z = alabeo). Se puede ajustar en Play y se ve al momento. Si va de espaldas, pon Y = 180.")]
    public Vector3 rotacionPerseguidor = Vector3.zero;
    public float tiempoRescate = 14f;
    [Tooltip("Segundos en los que el compañero se separa y se adelanta antes de que empiece a contar el tiempo.")]
    public float duracionSeparacion = 2.5f;
    public float distanciaHuida = 55f;            // A qué distancia por delante de la nave huye el compañero
    public float alturaHuida = 4f;                // Cuánto más alto que la nave vuela mientras huye
    public float anchoZigzag = 9f;                // Amplitud del zigzag lateral
    public float separacionPerseguidor = 9f;      // Distancia entre el compañero y el enemigo que le persigue
    public float cadenciaPerseguidor = 0.7f;

    public SistemaDialogos.Linea[] lineasAuxilio =
    {
        new SistemaDialogos.Linea("Slippy", "¡Tengo uno pegado a la cola! ¡Fox, quítamelo de encima!"),
        new SistemaDialogos.Linea("Falco", "Siempre igual, Slippy...", 0.8f),
    };
    public SistemaDialogos.Linea[] lineasPrisa = { new SistemaDialogos.Linea("Slippy", "¡Rápido, Fox! ¡No aguanto mucho más!", 0.8f) };
    public SistemaDialogos.Linea[] lineasRescatado =
    {
        new SistemaDialogos.Linea("Slippy", "¡Gracias, Fox! Te debo una."),
        new SistemaDialogos.Linea("Peppy", "Buen disparo.", 0.8f),
    };
    public SistemaDialogos.Linea[] lineasRetirada =
    {
        new SistemaDialogos.Linea("Slippy", "¡Me han dado! Vuelvo a la base a reparar la nave."),
        new SistemaDialogos.Linea("ROB", "Slippy abandona la misión.", 0.8f),
    };

    [Header("Fuego amigo")]
    public float esperaQueja = 5f;                // Segundos mínimos entre quejas del mismo compañero

    // ---------------------------------------------------------------- Estado que sobrevive a la recarga

    private static readonly HashSet<string> retirados = new HashSet<string>();
    private static readonly HashSet<string> retiradosEnCheckpoint = new HashSet<string>();
    private static bool rescateResuelto;
    private static bool rescateResueltoEnCheckpoint;

    // ---------------------------------------------------------------- Estado

    public MoveShip Nave { get; private set; }
    public Transform Jugador { get; private set; }
    public bool EnBoss { get; private set; }
    public bool Victoria { get; private set; }
    public GameObject Perseguidor { get; private set; }

    private readonly List<CompaneroEscuadrilla> activos = new List<CompaneroEscuadrilla>();
    private readonly List<MonoBehaviour> enemigosCache = new List<MonoBehaviour>();
    private float tiempoCache = -10f;
    private Material materialBrillo;
    private bool rescateArmado;
    private bool rescateEnCurso;
    private BossFinal boss;

    // ================================================================== Ciclo de vida

    void Awake()
    {
        Instancia = this;
    }

    void OnEnable()
    {
        BossFinal.OnBossActivado += AlActivarseBoss;
        BossFinal.OnBossDerrotado += AlDerrotarBoss;
        CheckpointManager.OnCheckpoint += AlCruzarCheckpoint;
    }

    void OnDisable()
    {
        BossFinal.OnBossActivado -= AlActivarseBoss;
        BossFinal.OnBossDerrotado -= AlDerrotarBoss;
        CheckpointManager.OnCheckpoint -= AlCruzarCheckpoint;
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        // Partida nueva: todos vuelven. Al reaparecer: como estaban en el último checkpoint.
        if (EstadoPartida.esReaparicion)
        {
            retirados.Clear();
            retirados.UnionWith(retiradosEnCheckpoint);
            rescateResuelto = rescateResueltoEnCheckpoint;
        }
        else
        {
            retirados.Clear();
            retiradosEnCheckpoint.Clear();
            rescateResuelto = false;
            rescateResueltoEnCheckpoint = false;
        }

        Nave = FindFirstObjectByType<MoveShip>();
        if (Nave == null) { enabled = false; return; }
        Jugador = Nave.transform;

        CrearMaterial();

        for (int i = 0; i < companeros.Length; i++)
        {
            DatosCompanero d = companeros[i];
            if (d == null || !d.activo || retirados.Contains(d.nombre)) continue;
            activos.Add(CrearCompanero(d, i));
        }

        // Solo se arma si la nave empieza antes del punto (al reaparecer más adelante no se repite)
        StartCoroutine(ArmarRescate());
    }

    private IEnumerator ArmarRescate()
    {
        yield return null;   // Espera a que CheckpointManager coloque la nave
        rescateArmado = Jugador != null && Jugador.position.z < zRescate;
    }

    void Update()
    {
        if (Jugador == null) return;

        if (eventoRescate && rescateArmado && !rescateResuelto && !rescateEnCurso && !EnBoss
            && Jugador.position.z >= zRescate)
        {
            rescateArmado = false;
            StartCoroutine(Rescate());
        }
    }

    // ================================================================== Eventos

    private void AlActivarseBoss()
    {
        EnBoss = true;
        boss = FindFirstObjectByType<BossFinal>();
    }

    private void AlDerrotarBoss()
    {
        Victoria = true;
        for (int i = 0; i < activos.Count; i++)
            if (activos[i] != null) activos[i].Celebrar(0.6f + i * 0.35f);
    }

    private void AlCruzarCheckpoint(int indice)
    {
        retiradosEnCheckpoint.Clear();
        retiradosEnCheckpoint.UnionWith(retirados);
        rescateResueltoEnCheckpoint = rescateResuelto;
    }

    public void MarcarRetirado(string nombre)
    {
        retirados.Add(nombre);
    }

    // ================================================================== Creación de las naves

    private CompaneroEscuadrilla CrearCompanero(DatosCompanero datos, int indice)
    {
        GameObject raiz = new GameObject("Companero_" + datos.nombre);
        raiz.transform.position = Vector3.zero;

        Transform pivote = new GameObject("Pivote").transform;
        pivote.SetParent(raiz.transform, false);

        Transform visual = new GameObject("Visual").transform;
        visual.SetParent(pivote, false);

        if (modeloNave != null)
        {
            GameObject m = Instantiate(modeloNave, visual);
            m.transform.localPosition = Vector3.zero;
            visual.localScale = Vector3.one * escalaModelo;
            LimpiarCopia(m);
        }
        else
        {
            visual.localScale = Jugador.lossyScale;
            HashSet<Transform> excluir = new HashSet<Transform>();
            if (Nave.barrelRollEffectObject != null) excluir.Add(Nave.barrelRollEffectObject.transform);
            if (Nave.engineThrusterObject != null && Nave.engineThrusterObject.scene.IsValid())
                excluir.Add(Nave.engineThrusterObject.transform);
            CopiarMallas(Jugador, visual, excluir);
        }

        // Tinte suave del color del compañero
        Renderer[] renders = visual.GetComponentsInChildren<Renderer>();
        Color tinte = Color.Lerp(Color.white, datos.color, intensidadTinte);
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        foreach (Renderer r in renders)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", tinte);
            mpb.SetColor("_Color", tinte);
            r.SetPropertyBlock(mpb);
        }

        // Tamaño de la nave para la estela y el collider
        Bounds b = new Bounds(raiz.transform.position, Vector3.one);
        bool primero = true;
        foreach (Renderer r in renders)
        {
            if (primero) { b = r.bounds; primero = false; }
            else b.Encapsulate(r.bounds);
        }
        float radio = Mathf.Max(0.8f, Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z)) * 0.8f);

        // Collider trigger + Rigidbody cinemático: solo sirve para detectar el fuego amigo.
        // No es IDaniable, así que el autoapuntado y las bombas lo ignoran.
        Rigidbody rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        SphereCollider col = raiz.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = radio;
        col.center = b.center - raiz.transform.position;

        if (estelaMotor && materialBrillo != null)
        {
            Transform punto = new GameObject("Estela").transform;
            punto.SetParent(pivote, false);
            punto.localPosition = new Vector3(b.center.x, b.center.y, b.min.z) - raiz.transform.position;
            TrailRenderer tr = punto.gameObject.AddComponent<TrailRenderer>();
            tr.sharedMaterial = materialBrillo;
            tr.time = 0.22f;
            tr.minVertexDistance = 0.2f;
            tr.widthMultiplier = anchoEstela;
            tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.Lerp(datos.color, Color.white, 0.5f), 0f), new GradientColorKey(datos.color, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
        }

        CompaneroEscuadrilla c = raiz.AddComponent<CompaneroEscuadrilla>();
        c.Configurar(this, datos, pivote, indice);
        return c;
    }

    // Copia solo las mallas visibles de la nave del jugador (sin scripts, colliders ni efectos)
    private void CopiarMallas(Transform origen, Transform destino, HashSet<Transform> excluir)
    {
        CopiarMalla(origen, destino);

        foreach (Transform hijo in origen)
        {
            if (excluir.Contains(hijo) || !hijo.gameObject.activeSelf) continue;
            if (hijo.GetComponent<TMPro.TMP_Text>() != null || hijo.GetComponent<Canvas>() != null) continue;
            if (hijo.GetComponent<ParticleSystem>() != null) continue;

            Transform copia = new GameObject(hijo.name).transform;
            copia.SetParent(destino, false);
            copia.localPosition = hijo.localPosition;
            copia.localRotation = hijo.localRotation;
            copia.localScale = hijo.localScale;
            CopiarMallas(hijo, copia, excluir);
        }
    }

    private static void CopiarMalla(Transform origen, Transform destino)
    {
        MeshFilter mf = origen.GetComponent<MeshFilter>();
        MeshRenderer mr = origen.GetComponent<MeshRenderer>();
        if (mf == null || mr == null || !mr.enabled || mf.sharedMesh == null) return;

        destino.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
        MeshRenderer nuevo = destino.gameObject.AddComponent<MeshRenderer>();
        nuevo.sharedMaterials = mr.sharedMaterials;
        nuevo.shadowCastingMode = mr.shadowCastingMode;
    }

    // Si se usa un modelo propio, le quitamos todo lo que no sea visual
    private static void LimpiarCopia(GameObject obj)
    {
        foreach (MonoBehaviour mb in obj.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
        foreach (Collider c in obj.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (Rigidbody r in obj.GetComponentsInChildren<Rigidbody>(true)) Destroy(r);
        foreach (AudioSource a in obj.GetComponentsInChildren<AudioSource>(true)) Destroy(a);
    }

    private void CrearMaterial()
    {
        if (EfectosVisuales.Instancia != null && EfectosVisuales.Instancia.materialParticulas != null)
        {
            materialBrillo = EfectosVisuales.Instancia.materialParticulas;
            return;
        }
        Shader s = Shader.Find("Sprites/Default");
        if (s != null) materialBrillo = new Material(s);
    }

    // ================================================================== Disparos

    // Busca un enemigo vivo delante del compañero y a la vista
    public Transform BuscarObjetivo(Vector3 desde)
    {
        if (EnBoss)
        {
            if (boss == null || Victoria) return null;
            return boss.modelo != null ? boss.modelo : boss.transform;
        }

        if (Time.time - tiempoCache > 0.5f) RefrescarEnemigos();

        Transform mejor = null;
        float mejorDist = float.MaxValue;
        foreach (MonoBehaviour e in enemigosCache)
        {
            if (e == null || !e.enabled || !e.gameObject.activeInHierarchy) continue;
            if (Perseguidor != null && e.gameObject == Perseguidor) continue;
            if (e.GetComponent<AnimacionMuerteEnemigo>() != null) continue;

            Vector3 p = e.transform.position;
            float dz = p.z - desde.z;
            if (dz < 8f || dz > alcanceDisparo) continue;
            if (Mathf.Abs(p.x - desde.x) > 25f) continue;

            float d = (p - desde).sqrMagnitude;
            if (d >= mejorDist) continue;

            // Que no haya un edificio en medio
            if (Physics.Linecast(desde, p, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(e.transform))
                continue;

            mejor = e.transform;
            mejorDist = d;
        }
        return mejor;
    }

    private void RefrescarEnemigos()
    {
        tiempoCache = Time.time;
        enemigosCache.Clear();
        enemigosCache.AddRange(FindObjectsByType<EnemigoA>(FindObjectsSortMode.None));
        enemigosCache.AddRange(FindObjectsByType<EnemigoKamikaze>(FindObjectsSortMode.None));
        enemigosCache.AddRange(FindObjectsByType<EnemigoTorreta>(FindObjectsSortMode.None));
    }

    // Daña al enemigo solo si no lo mata: el derribo se lo dejamos al jugador
    public static void DanioSinRematar(Transform objetivo, int danio)
    {
        if (objetivo == null || danio <= 0) return;

        EnemigoA a = objetivo.GetComponentInParent<EnemigoA>();
        if (a != null) { if (a.vida > danio) a.RecibirDanio(danio); return; }

        EnemigoKamikaze k = objetivo.GetComponentInParent<EnemigoKamikaze>();
        if (k != null) { if (k.vida > danio) k.RecibirDanio(danio); return; }

        EnemigoTorreta t = objetivo.GetComponentInParent<EnemigoTorreta>();
        if (t != null && t.vida > danio) t.RecibirDanio(danio);
    }

    // Láser visual que vuela hacia el objetivo. Si acierta, llama a alImpactar con el punto de impacto.
    public void LanzarLaser(Vector3 origen, Transform objetivo, bool acierta, Color color, System.Action<Vector3> alImpactar)
    {
        if (objetivo == null) return;
        StartCoroutine(RutinaLaser(origen, objetivo, acierta, color, alImpactar));
    }

    private IEnumerator RutinaLaser(Vector3 origen, Transform objetivo, bool acierta, Color color, System.Action<Vector3> alImpactar)
    {
        GameObject go = new GameObject("LaserCompanero");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        if (materialBrillo != null) lr.sharedMaterial = materialBrillo;
        lr.positionCount = 2;
        lr.widthMultiplier = 0.22f;
        lr.startColor = color;
        lr.endColor = Color.Lerp(color, Color.white, 0.6f);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.SetPosition(0, origen);
        lr.SetPosition(1, origen);

        // Si falla, el disparo sale hacia un punto a unos metros del objetivo y sigue recto
        Vector3 dirFallo = Vector3.forward;
        if (!acierta)
        {
            Vector3 puntoFallo = objetivo.position + Random.onUnitSphere * Random.Range(2.5f, 4.5f);
            dirFallo = (puntoFallo - origen).normalized;
        }

        Vector3 pos = origen;
        const float velocidad = 140f;
        const float largo = 3.5f;
        float vida = 0f;

        while (vida < 1.2f)
        {
            vida += Time.deltaTime;
            float paso = velocidad * Time.deltaTime;
            Vector3 dir = dirFallo;

            if (acierta)
            {
                if (objetivo == null) break;
                Vector3 hacia = objetivo.position - pos;
                if (hacia.magnitude <= paso)
                {
                    alImpactar?.Invoke(objetivo.position);
                    break;
                }
                dir = hacia.normalized;
            }

            pos += dir * paso;
            lr.SetPosition(0, pos - dir * largo);
            lr.SetPosition(1, pos);
            yield return null;
        }

        Destroy(go);
    }

    public void SonarDisparo(Vector3 posicion)
    {
        AudioClip clip = sonidoDisparo;
        if (clip == null && Nave != null)
        {
            LaserShoot ls = Nave.GetComponent<LaserShoot>();
            if (ls != null) clip = ls.normalLaserClip;
        }
        GestorAudio.Sonar(clip, posicion, volumenDisparo, 0.12f);
    }

    // ================================================================== Rescate

    private IEnumerator Rescate()
    {
        CompaneroEscuadrilla victima = null;
        foreach (CompaneroEscuadrilla c in activos)
            if (c != null && c.Datos.nombre == companeroEnApuros && c.EnFormacion) victima = c;

        if (victima == null || prefabPerseguidor == null) { rescateResuelto = true; yield break; }

        rescateEnCurso = true;
        victima.DestinoRescate = victima.transform.position;
        victima.EmpezarRescate();
        if (SistemaDialogos.Instancia != null) SistemaDialogos.Instancia.Encolar(lineasAuxilio, true);

        // El compañero rompe la formación hacia el lado en el que ya estaba
        float lado = victima.transform.position.x >= Jugador.position.x ? 1f : -1f;

        // El enemigo aparece detrás de la cámara, en el lado contrario, y adelanta a la nave
        // para que se vea bien cómo va a por el compañero. Su script queda desactivado: lo movemos nosotros.
        Vector3 inicio = Jugador.position + new Vector3(-lado * 6f, 3f, -25f);
        GameObject enemigo = Instantiate(prefabPerseguidor, inicio, prefabPerseguidor.transform.rotation);
        Perseguidor = enemigo;
        Quaternion rotOriginal = enemigo.transform.rotation;
        List<MonoBehaviour> scripts = new List<MonoBehaviour>();
        foreach (MonoBehaviour mb in enemigo.GetComponents<MonoBehaviour>())
        {
            if (mb is EnemigoA || mb is EnemigoKamikaze || mb is EnemigoTorreta)
            {
                mb.enabled = false;
                scripts.Add(mb);
            }
        }

        Vector3 narizModelo = modeloPerseguidorMiraAtras ? Vector3.back : Vector3.forward;
        Quaternion correccion = Quaternion.Inverse(Quaternion.LookRotation(narizModelo)) * rotOriginal;
        Vector3 ultimaDir = Vector3.forward;

        Vector3 relEnemigo = inicio - Jugador.position;
        Vector3 velEnemigo = Vector3.zero;
        float tiempoTotal = 0f;   // Desde que empieza el evento (para el zigzag)
        float t = 0f;             // Tiempo de rescate: empieza a contar cuando ya están separados
        float proximoDisparo = 0.4f;
        bool avisado = false;
        bool salvado = false;
        bool abortado = false;

        while (t < tiempoRescate)
        {
            tiempoTotal += Time.deltaTime;
            bool separando = tiempoTotal < duracionSeparacion;
            if (!separando) t += Time.deltaTime;

            if (enemigo == null || enemigo.GetComponent<AnimacionMuerteEnemigo>() != null) { salvado = true; break; }
            if (EnBoss || Nave == null || Nave.IsFallingOnDeath || victima == null) { abortado = true; break; }

            // El compañero se adelanta y huye zigzagueando, bien separado de la nave
            float zz = tiempoTotal - duracionSeparacion;
            Vector3 huida;
            if (separando)
                huida = Jugador.position + new Vector3(lado * anchoZigzag * 0.7f, alturaHuida + 1.5f, distanciaHuida);
            else
                huida = Jugador.position + new Vector3(
                    lado * anchoZigzag * 0.7f * Mathf.Cos(zz * 0.6f) - Jugador.position.x * 0.5f,
                    alturaHuida + Mathf.Sin(zz * 1.1f) * 1.5f,
                    distanciaHuida + Mathf.Sin(zz * 0.8f) * 4f);
            huida.x = Mathf.Clamp(huida.x, -limiteX, limiteX);
            huida.y = Mathf.Clamp(huida.y, alturaMinima, alturaMaxima);
            victima.DestinoRescate = huida;

            // El enemigo le sigue a la cola (al principio va más rápido para alcanzarle)
            Vector3 objetivoRel = (victima.transform.position + new Vector3(0f, -0.8f, -separacionPerseguidor)) - Jugador.position;
            relEnemigo = Vector3.SmoothDamp(relEnemigo, objetivoRel, ref velEnemigo, separando ? 0.7f : 0.45f);
            enemigo.transform.position = Jugador.position + relEnemigo;

            Vector3 dir = victima.transform.position - enemigo.transform.position;
            if (dir.sqrMagnitude > 0.01f) ultimaDir = dir.normalized;
            enemigo.transform.rotation = Quaternion.LookRotation(ultimaDir) * Quaternion.Euler(rotacionPerseguidor) * correccion;

            // Le dispara (efecto visual) solo cuando ya le ha alcanzado
            if (!separando)
            {
                proximoDisparo -= Time.deltaTime;
                if (proximoDisparo <= 0f)
                {
                    proximoDisparo = cadenciaPerseguidor;
                    bool da = Random.value < 0.5f;
                    CompaneroEscuadrilla v = victima;
                    LanzarLaser(enemigo.transform.position, victima.transform, da,
                        EfectosVisuales.ColorLaserEnemigo, p => { if (v != null) v.RecibirImpactoVisual(p); });
                    GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.disparoEnemigo : null,
                        enemigo.transform.position, 0.25f);
                }
            }

            if (!avisado && t > tiempoRescate * 0.55f)
            {
                avisado = true;
                if (SistemaDialogos.Instancia != null) SistemaDialogos.Instancia.Encolar(lineasPrisa, true);
            }

            yield return null;
        }

        Perseguidor = null;
        rescateEnCurso = false;

        if (abortado)
        {
            if (victima != null) victima.VolverAFormacion();
            if (enemigo != null && enemigo.GetComponent<AnimacionMuerteEnemigo>() == null) Destroy(enemigo);
            yield break;
        }

        rescateResuelto = true;

        if (salvado)
        {
            victima.VolverAFormacion();
            victima.Tonel();
            if (SistemaDialogos.Instancia != null) SistemaDialogos.Instancia.Encolar(lineasRescatado, true);
        }
        else
        {
            victima.Retirarse();
            activos.Remove(victima);
            MarcarRetirado(victima.Datos.nombre);
            if (SistemaDialogos.Instancia != null) SistemaDialogos.Instancia.Encolar(lineasRetirada, true);

            // El enemigo pasa a comportarse como uno normal y va a por el jugador
            if (enemigo != null)
            {
                enemigo.transform.rotation = rotOriginal;
                foreach (MonoBehaviour mb in scripts) if (mb != null) mb.enabled = true;
            }
        }
    }
}
