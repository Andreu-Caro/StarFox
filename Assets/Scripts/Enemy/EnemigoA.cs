using UnityEngine;

public class EnemigoA : MonoBehaviour, IDaniable
{
    [Header("Estadísticas y Combate")]
    public int vida = 30;
    public int danioPorChoque = 20;

    [Header("Movimiento en el Raíl (Eje Z y Zigzag X)")]
    public float velocidadZ = 12f;          // Velocidad hacia el jugador (-Z)
    public float amplitudZigZag = 6f;       // Ancho del movimiento lateral
    public float frecuenciaZigZag = 2f;     // Rapidez del vaivén
    public float limiteLateralX = 18f;      // Evita que salga de tu rango [-20, 20]

    [Header("Activación por Distancia")]
    public float distanciaActivacion = 120f;  // Empieza a moverse/disparar a esta distancia
    public float distanciaDestruccion = -10f; // Se borra en cuanto queda detrás de la nave

    [Header("Disparo")]
    public GameObject balaEnemigaPrefab;
    public Transform puntoDisparo;           // Opcional: un objeto vacío en el morro
    public float cadenciaDisparo = 2.5f;
    public float distanciaMinimaDisparo = 28f; // Deja de disparar antes de cruzarse con Ship

    [Header("Feedback Visual, Audio y Drops")]
    public GameObject explosionPrefab;
    public AudioClip sonidoExplosion;
    public GameObject[] itemsDrop;
    [Range(0f, 1f)] public float probabilidadDrop = 0.35f;

    private Transform jugador;
    private float posXInicial;
    private float temporizadorDisparo;
    private float desfaseAleatorio;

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
        // Busca la nave activa en escena (prioriza el objeto con MoveShip para leer su Z real)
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

        posXInicial = transform.position.x;
        desfaseAleatorio = Random.Range(0f, Mathf.PI * 2f);
        temporizadorDisparo = cadenciaDisparo * 0.5f;
    }

    void Update()
    {
        if (jugador == null) return;

        // Distancia positiva = el enemigo está DELANTE de la nave
        // Distancia negativa = la nave ya SUPERÓ al enemigo
        float distanciaZ = transform.position.z - jugador.position.z;

        // 1. Si está demasiado lejos, espera inactivo
        if (distanciaZ > distanciaActivacion) return;

        // 2. Si el jugador ya lo ha dejado atrás, se elimina para liberar memoria
        if (distanciaZ < distanciaDestruccion)
        {
            Destroy(gameObject);
            return;
        }

        // 3. Movimiento: avance hacia -Z + oscilación lateral en X limitada al escenario
        float nuevaZ = transform.position.z - (velocidadZ * Time.deltaTime);
        float nuevaX = posXInicial + Mathf.Sin(Time.time * frecuenciaZigZag + desfaseAleatorio) * amplitudZigZag;
        nuevaX = Mathf.Clamp(nuevaX, -limiteLateralX, limiteLateralX);

        transform.position = new Vector3(nuevaX, transform.position.y, nuevaZ);

        // 4. Solo dispara mientras esté por delante de la nave con margen suficiente
        if (JugadorEstaDelante(distanciaZ))
        {
            temporizadorDisparo -= Time.deltaTime;
            if (temporizadorDisparo <= 0f)
            {
                Disparar();
                temporizadorDisparo = cadenciaDisparo;
            }
        }
    }

    private bool JugadorEstaDelante(float distanciaZ)
    {
        return distanciaZ > distanciaMinimaDisparo && distanciaZ <= distanciaActivacion;
    }

    void Disparar()
    {
        if (balaEnemigaPrefab == null || jugador == null) return;

        // Doble seguridad: si la nave ya está al lado o detrás, cancela el disparo
        float distanciaZ = transform.position.z - jugador.position.z;
        if (!JugadorEstaDelante(distanciaZ)) return;

        Vector3 origen = (puntoDisparo != null) ? puntoDisparo.position : transform.position;
        GameObject bala = Instantiate(balaEnemigaPrefab, origen, Quaternion.identity);

        // Orienta la bala directamente hacia la posición actual del jugador
        bala.transform.LookAt(jugador.position);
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
            {
                saludJugador.RecibirDaño(danioPorChoque);
            }
            Morir(true);
        }
    }

}