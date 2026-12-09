using UnityEngine;

public class EnemigoKamikaze : MonoBehaviour, IDaniable
{
    [Header("Estadísticas y Combate")]
    public int vida = 20;                    // Menos vida que Enemy_A, pero muy rápido
    public int danioPorChoque = 30;          // Alto daño si logra impactar

    [Header("Fases de Movimiento")]
    public float distanciaActivacion = 190f; // Entra en escena desde la niebla
    public float distanciaCarga = 115f;      // A esta distancia fija objetivo y acelera al máximo
    public float distanciaDestruccion = -12f;

    [Header("Velocidades")]
    public float velocidadPatrullaZ = 14f;   // Velocidad antes de fijar objetivo
    public float velocidadSeguimientoXY = 7f;// Qué tan rápido se alinea contigo antes de lanzarse
    public float velocidadEmbestidaZ = 42f;  // Aceleración brutal en la fase final
    public float giroAlEmbestir = 360f;      // Rotación sobre su propio eje Z al lanzarse (efecto visual)
    public float limiteLateralX = 19f;

    [Header("Feedback Visual, Audio y Drops")]
    public GameObject explosionPrefab;
    public AudioClip sonidoExplosion;
    public AudioClip sonidoAceleracion;      // Opcional: silbido/motor al lanzarse
    public GameObject[] itemsDrop;
    [Range(0f, 1f)] public float probabilidadDrop = 0.25f;

    private Transform jugador;
    private bool objetivoFijado = false;
    private Vector3 direccionEmbestida;

    private bool muerto = false;

    void Awake()
    {
        // Los colliders del enemigo deben ser trigger: si no, OnTriggerEnter nunca se llama al chocar
        // con la nave (que tiene collider sólido) y el choque no hacía daño.
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.isTrigger = true;
    }

    void Start()
    {
        MoveShip naveJugador = FindFirstObjectByType<MoveShip>();
        if (naveJugador != null)
        {
            jugador = naveJugador.transform;
        }
        else
        {
            GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
            if (objJugador != null)
                jugador = objJugador.transform;
        }
    }

    void Update()
    {
        if (jugador == null) return;

        float distanciaZ = transform.position.z - jugador.position.z;

        // 1. Espera inactivo fuera de la niebla
        if (distanciaZ > distanciaActivacion) return;

        // 2. Se destruye al quedar atrás
        if (distanciaZ < distanciaDestruccion)
        {
            Destroy(gameObject);
            return;
        }

        // FASE 1: Aproximación y alineación con la nave del jugador
        if (!objetivoFijado && distanciaZ > distanciaCarga)
        {
            float nuevaZ = transform.position.z - (velocidadPatrullaZ * Time.deltaTime);
            float objetivoX = Mathf.Clamp(jugador.position.x, -limiteLateralX, limiteLateralX);
            float nuevaX = Mathf.Lerp(transform.position.x, objetivoX, velocidadSeguimientoXY * Time.deltaTime);
            float nuevaY = Mathf.Lerp(transform.position.y, jugador.position.y, velocidadSeguimientoXY * Time.deltaTime);

            transform.position = new Vector3(nuevaX, nuevaY, nuevaZ);
            transform.LookAt(jugador.position);
        }
        // FASE 2: Fija la trayectoria en línea recta y se lanza a toda velocidad
        else
        {
            if (!objetivoFijado)
            {
                objetivoFijado = true;
                // Calcula la dirección recta hacia donde está la nave en ese instante (para que sea esquivable)
                Vector3 puntoImpacto = new Vector3(
                    Mathf.Clamp(jugador.position.x, -limiteLateralX, limiteLateralX),
                    jugador.position.y,
                    jugador.position.z
                );
                direccionEmbestida = (puntoImpacto - transform.position).normalized;

                GestorAudio.Sonar(sonidoAceleracion, GestorAudio.Instancia != null ? GestorAudio.Instancia.cargaKamikaze : null, transform.position, 0.8f);
            }

            // Avanza siguiendo la trayectoria fijada + rotación visual sobre sí mismo
            transform.position += direccionEmbestida * velocidadEmbestidaZ * Time.deltaTime;
            transform.Rotate(Vector3.forward * giroAlEmbestir * Time.deltaTime, Space.Self);
        }
    }

    public void RecibirDanio(int cantidad)
    {
        if (muerto) return;
        vida -= cantidad;
        if (vida <= 0)
        {
            Morir();
        }
        else
        {
            FlashGolpe.Flash(gameObject);   // Feedback de impacto
            GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.golpeEnemigo : null, transform.position, 0.6f);
        }
    }

    void Morir(bool porChoque = false)
    {
        if (muerto) return;
        muerto = true;

        // Cuenta para el marcador solo si lo ha derribado el jugador (no si ha chocado contra él)
        if (!porChoque) MarcadorHits.RegistrarDerribo(transform.position);

        SistemaDrops.Soltar(itemsDrop, probabilidadDrop, transform.position);

        // Animación de muerte en vez de desaparecer de golpe (la explosión y el sonido los lanza la animación)
        AnimacionMuerteEnemigo.Iniciar(gameObject,
            porChoque ? AnimacionMuerteEnemigo.Tipo.Inmediata : AnimacionMuerteEnemigo.Tipo.Caida,
            explosionPrefab, sonidoExplosion);
    }

    void OnTriggerEnter(Collider other)
    {
        if (muerto) return;
        if (other.CompareTag("Player") || other.GetComponentInParent<SistemaEscudoYVidas>() != null)
        {
            SistemaEscudoYVidas saludJugador = other.GetComponentInParent<SistemaEscudoYVidas>();
            if (saludJugador != null)
                saludJugador.RecibirDaño(danioPorChoque);

            Morir(true);
        }
    }
}