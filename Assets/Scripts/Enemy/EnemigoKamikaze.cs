using UnityEngine;

public class EnemigoKamikaze : MonoBehaviour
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

                if (sonidoAceleracion != null)
                    AudioSource.PlayClipAtPoint(sonidoAceleracion, transform.position);
            }

            // Avanza siguiendo la trayectoria fijada + rotación visual sobre sí mismo
            transform.position += direccionEmbestida * velocidadEmbestidaZ * Time.deltaTime;
            transform.Rotate(Vector3.forward * giroAlEmbestir * Time.deltaTime, Space.Self);
        }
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
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        if (sonidoExplosion != null)
            AudioSource.PlayClipAtPoint(sonidoExplosion, transform.position);

        if (itemsDrop != null && itemsDrop.Length > 0 && Random.value <= probabilidadDrop)
        {
            int indiceAleatorio = Random.Range(0, itemsDrop.Length);
            if (itemsDrop[indiceAleatorio] != null)
                Instantiate(itemsDrop[indiceAleatorio], transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            SistemaEscudoYVidas saludJugador = other.GetComponentInParent<SistemaEscudoYVidas>();
            if (saludJugador != null)
                saludJugador.RecibirDaño(danioPorChoque);

            Morir();
        }
    }
}