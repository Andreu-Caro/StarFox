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

    [Header("Activación por Distancia")]
    public float distanciaActivacion = 120f; // Empieza a moverse/disparar a esta distancia
    public float distanciaDestruccion = -15f;// Se borra si queda detrás de la cámara

    [Header("Disparo")]
    public GameObject balaEnemigaPrefab;
    public Transform puntoDisparo;          // Opcional: un objeto vacío en el morro
    public float cadenciaDisparo = 2.5f;

    [Header("Feedback Visual, Audio y Drops")]
    public GameObject explosionPrefab;      // Sistema de partículas de explosión
    public AudioClip sonidoExplosion;       // Clip de audio al morir
    public GameObject[] itemsDrop;          // Arrastra aquí Supply Ring / Laser Upgrade
    [Range(0f, 1f)] public float probabilidadDrop = 0.35f;

    private Transform jugador;
    private float posXInicial;
    private float temporizadorDisparo;
    private float desfaseAleatorio;

    void Start()
    {
        // Busca automáticamente la nave por su Tag
        GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
        if (objJugador != null)
        {
            jugador = objJugador.transform;
        }

        posXInicial = transform.position.x;
        // Evita que todos los enemigos en fila hagan el zigzag exactamente a la vez
        desfaseAleatorio = Random.Range(0f, Mathf.PI * 2f);
        temporizadorDisparo = cadenciaDisparo * 0.5f;
    }

    void Update()
    {
        if (jugador == null) return;

        // Calculamos la distancia respecto al jugador en el eje Z
        float distanciaZ = transform.position.z - jugador.position.z;

        // 1. Si está demasiado lejos, espera inactivo
        if (distanciaZ > distanciaActivacion) return;

        // 2. Si el jugador ya lo ha dejado atrás, se elimina para liberar memoria
        if (distanciaZ < distanciaDestruccion)
        {
            Destroy(gameObject);
            return;
        }

        // 3. Movimiento: avance hacia -Z + oscilación lateral en X
        float nuevaZ = transform.position.z - (velocidadZ * Time.deltaTime);
        float nuevaX = posXInicial + Mathf.Sin(Time.time * frecuenciaZigZag + desfaseAleatorio) * amplitudZigZag;
        transform.position = new Vector3(nuevaX, transform.position.y, nuevaZ);

        // 4. Lógica de disparo con enfriamiento (cooldown)
        temporizadorDisparo -= Time.deltaTime;
        if (temporizadorDisparo <= 0f && distanciaZ > 15f)
        {
            Disparar();
            temporizadorDisparo = cadenciaDisparo;
        }
    }

    void Disparar()
    {
        if (balaEnemigaPrefab == null) return;

        Vector3 origen = (puntoDisparo != null) ? puntoDisparo.position : transform.position;
        GameObject bala = Instantiate(balaEnemigaPrefab, origen, Quaternion.identity);

        // Orienta la bola directamente hacia la posición actual del jugador
        bala.transform.LookAt(jugador.position);
    }

    // Este método lo llamará el láser o bomba del jugador al impactar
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
        // Respuesta visual (partículas) exigida en el apartado de interactividad
        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        // Respuesta sonora independiente de la destrucción del objeto
        if (sonidoExplosion != null)
        {
            AudioSource.PlayClipAtPoint(sonidoExplosion, transform.position);
        }

        // Probabilidad de soltar un ítem recolectable (Supply Ring, Laser Upgrade, etc.)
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

    // Si el enemigo choca físicamente contra la nave del jugador
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Llama al método de recibir daño del script del jugador
            other.SendMessage("RecibirDanio", danioPorChoque, SendMessageOptions.DontRequireReceiver);
            Morir();
        }
    }
}
