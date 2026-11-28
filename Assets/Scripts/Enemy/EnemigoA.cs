using UnityEngine;

public class EnemigoA : MonoBehaviour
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
        vida -= cantidad;
        if (vida <= 0)
        {
            Morir();
        }
    }

    void Morir()
    {
        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        if (sonidoExplosion != null)
        {
            AudioSource.PlayClipAtPoint(sonidoExplosion, transform.position);
        }

        if (itemsDrop != null && itemsDrop.Length > 0 && Random.value <= probabilidadDrop)
        {
            int indiceAleatorio = Random.Range(0, itemsDrop.Length);
            if (itemsDrop[indiceAleatorio] != null)
            {
                Instantiate(itemsDrop[indiceAleatorio], transform.position, Quaternion.identity);
            }
        }

        Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            SistemaEscudoYVidas saludJugador = other.GetComponentInParent<SistemaEscudoYVidas>();
            if (saludJugador != null)
            {
                saludJugador.RecibirDaño(danioPorChoque);
            }
            Morir();
        }
    }

}