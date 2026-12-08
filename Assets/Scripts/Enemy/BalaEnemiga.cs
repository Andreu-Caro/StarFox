using UnityEngine;

// Bala de los enemigos y del boss.
// - Apunta al centro REAL de la nave (centro de su collider), no al pivote del objeto,
//   así no se va hacia el suelo aunque el pivote de la nave esté más abajo que el modelo.
// - Detecta el impacto con un SphereCast entre frames: no depende del tamaño del collider
//   del prefab (el de Red medía 0,04 unidades) ni de que la bala vaya muy rápido.
public class BalaEnemiga : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 45f;
    public float tiempoVida = 5f;
    [Tooltip("Si está activo, la bala se reorienta al nacer hacia el centro de la nave. El boss lo desactiva para sus abanicos y anillos.")]
    public bool autoApuntar = true;

    [Header("Impacto")]
    public int danio = 10;
    public float radioImpacto = 0.6f;          // Radio de la "bola" de colisión de la bala
    [Tooltip("Durante estos primeros metros la bala ignora edificios y obstáculos (las torretas están encima de edificios)")]
    public float distanciaSeguridad = 4f;
    public GameObject efectoImpactoPrefab;     // Opcional: chispas al chocar

    [Header("Aspecto (opcional)")]
    public float pulsoEscala = 0.15f;          // Late un poco para que parezca energía
    public float velocidadPulso = 25f;

    private Vector3 direccion;
    private Vector3 posicionAnterior;
    private Vector3 escalaBase;
    private bool usada = false;
    private Vector3 posicionInicial;

    private static SistemaEscudoYVidas saludJugador;
    private static Collider colliderJugador;

    void Awake()
    {
        // El prefab Red tenía Rigidbody dinámico con gravedad: lo dejamos kinematic y sin gravedad
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.isTrigger = true;

        escalaBase = transform.localScale;
    }

    void Start()
    {
        BuscarJugador();

        if (autoApuntar && saludJugador != null)
        {
            Vector3 objetivo = CentroJugador();
            Vector3 dir = objetivo - transform.position;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        direccion = transform.forward;
        posicionAnterior = transform.position;
        posicionInicial = transform.position;

        // Fogonazo en la boca del cañón
        EfectosVisuales.Destello(transform.position, EfectosVisuales.ColorLaserEnemigo, 1.5f, 0.08f);
        GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.disparoEnemigo : null, transform.position, 0.45f);

        Destroy(gameObject, tiempoVida);
    }

    void Update()
    {
        if (usada) return;

        // Avanza en línea recta en la dirección fijada al nacer (en coordenadas de mundo)
        transform.position += direccion * velocidad * Time.deltaTime;

        if (pulsoEscala > 0f)
            transform.localScale = escalaBase * (1f + Mathf.Sin(Time.time * velocidadPulso) * pulsoEscala);

        ComprobarImpacto();

        // Si ya ha pasado por detrás de la nave, se elimina antes de llegar a la cámara
        if (!usada && saludJugador != null && transform.position.z < saludJugador.transform.position.z - 2f)
            Destroy(gameObject);

        posicionAnterior = transform.position;
    }

    private void ComprobarImpacto()
    {
        Vector3 delta = transform.position - posicionAnterior;
        float distancia = delta.magnitude;
        if (distancia < 0.0001f) return;

        RaycastHit[] hits = Physics.SphereCastAll(posicionAnterior, radioImpacto, delta / distancia, distancia, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Collider c = hit.collider;
            if (c == null || c.transform.IsChildOf(transform)) continue;

            SistemaEscudoYVidas salud = c.GetComponentInParent<SistemaEscudoYVidas>();
            if (salud != null)
            {
                salud.RecibirDaño(danio, hit.point);
                Impactar(hit.point, false);
                return;
            }

            if ((c.CompareTag("Obstacle") || c.CompareTag("Building")) && FueraDeZonaSegura())
            {
                Impactar(hit.point, true);
                return;
            }
        }
    }

    // Por si acaso el trigger detecta algo que el SphereCast no
    void OnTriggerEnter(Collider other)
    {
        if (usada) return;

        SistemaEscudoYVidas salud = other.GetComponentInParent<SistemaEscudoYVidas>();
        if (salud != null)
        {
            salud.RecibirDaño(danio, transform.position);
            Impactar(transform.position, false);
        }
        else if ((other.CompareTag("Obstacle") || other.CompareTag("Building")) && FueraDeZonaSegura())
        {
            Impactar(transform.position, true);
        }
    }

    private bool FueraDeZonaSegura()
    {
        return (transform.position - posicionInicial).sqrMagnitude > distanciaSeguridad * distanciaSeguridad;
    }

    private void Impactar(Vector3 punto, bool contraEscenario)
    {
        if (usada) return;
        usada = true;

        // El impacto en la nave ya lanza sus efectos en SistemaEscudoYVidas
        if (contraEscenario)
            EfectosVisuales.Chispas(punto, EfectosVisuales.ColorLaserEnemigo, 6, 7f, 0.2f);

        if (efectoImpactoPrefab != null)
            Destroy(Instantiate(efectoImpactoPrefab, punto, Quaternion.identity), 2f);

        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ Utilidades estáticas

    private static void BuscarJugador()
    {
        if (saludJugador == null)
        {
            saludJugador = FindFirstObjectByType<SistemaEscudoYVidas>();
            colliderJugador = saludJugador != null ? saludJugador.GetComponentInChildren<Collider>() : null;
        }
    }

    // Centro visible de la nave: el centro de su collider (o del modelo si no tiene collider).
    // Los enemigos pueden usarlo para apuntar: bala.transform.LookAt(BalaEnemiga.CentroJugador());
    public static Vector3 CentroJugador()
    {
        BuscarJugador();
        if (saludJugador == null) return Vector3.zero;

        if (colliderJugador != null && colliderJugador.enabled)
            return colliderJugador.bounds.center;

        Renderer r = saludJugador.GetComponentInChildren<Renderer>();
        return r != null ? r.bounds.center : saludJugador.transform.position;
    }
}
