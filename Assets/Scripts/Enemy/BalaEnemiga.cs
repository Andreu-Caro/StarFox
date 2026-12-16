using UnityEngine;

// Bala de los enemigos y del boss.
public class BalaEnemiga : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 45f;
    public float tiempoVida = 5f;
    [Tooltip("Bala se reorienta al nacer hacia el centro de la nave")]
    public bool autoApuntar = true;

    [Header("Impacto")]
    public int danio = 10;
    public float radioImpacto = 0.6f;          
    [Tooltip("Bala ignora edificios y obstáculos")]
    public float distanciaSeguridad = 4f;
    public GameObject efectoImpactoPrefab;     

    [Header("Aspecto")]
    public float pulsoEscala = 0.15f;          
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

        EfectosVisuales.Destello(transform.position, EfectosVisuales.ColorLaserEnemigo, 1.5f, 0.08f);
        GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.disparoEnemigo : null, transform.position, 0.45f);

        Destroy(gameObject, tiempoVida);
    }

    void Update()
    {
        if (usada) return;

        // Avanza en línea recta en la dirección fijada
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


    private static void BuscarJugador()
    {
        if (saludJugador == null)
        {
            saludJugador = FindFirstObjectByType<SistemaEscudoYVidas>();
            colliderJugador = saludJugador != null ? saludJugador.GetComponentInChildren<Collider>() : null;
        }
    }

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
