using System.Collections;
using UnityEngine;

public class EnemigoTorreta : MonoBehaviour, IDaniable
{
    [Header("Estadísticas y Combate")]
    public int vida = 45;
    public int danioPorChoque = 25;

    [Header("Apuntado y Rotación")]
    public Transform cabezaTorreta;          // Opcional: parte superior que gira (si se deja vacío, gira todo el objeto)
    public float velocidadRotacion = 6f;

    [Header("Activación y Visibilidad por Distancia")]
    public float distanciaActivacion = 190f;
    public float distanciaMaximaDisparo = 145f; // Empieza a disparar cuando ya es visible en la niebla
    public float distanciaMinimaDisparo = 30f;  // Deja de disparar antes de que la nave la sobrepase
    public float distanciaDestruccion = -15f;

    [Header("Disparo en Ráfaga")]
    public GameObject balaEnemigaPrefab;
    public Transform puntoDisparo;
    public int balasPorRafaga = 3;
    public float intervaloEntreBalas = 0.22f;
    public float tiempoEnfriamiento = 2.8f;

    [Header("Feedback Visual, Audio y Drops")]
    public GameObject explosionPrefab;
    public AudioClip sonidoExplosion;
    public GameObject[] itemsDrop;
    [Range(0f, 1f)] public float probabilidadDrop = 0.4f;

    private Transform jugador;
    private float temporizadorEnfriamiento;
    private bool disparandoRafaga = false;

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

        if (cabezaTorreta == null)
            cabezaTorreta = transform;

        temporizadorEnfriamiento = tiempoEnfriamiento * 0.5f;
    }

    void Update()
    {
        if (jugador == null) return;

        float distanciaZ = transform.position.z - jugador.position.z;

        // 1. Espera inactiva fuera del rango de niebla
        if (distanciaZ > distanciaActivacion) return;

        // 2. Se destruye cuando queda atrás de la nave
        if (distanciaZ < distanciaDestruccion)
        {
            Destroy(gameObject);
            return;
        }

        // 3. Rota hacia el jugador mientras esté delante
        if (distanciaZ > 5f)
        {
            Vector3 direccion = (jugador.position - cabezaTorreta.position).normalized;
            if (direccion != Vector3.zero)
            {
                Quaternion rotacionObjetivo = Quaternion.LookRotation(direccion);
                cabezaTorreta.rotation = Quaternion.Slerp(cabezaTorreta.rotation, rotacionObjetivo, velocidadRotacion * Time.deltaTime);
            }
        }

        // 4. Control de ráfaga dentro de la ventana frontal visible
        if (!disparandoRafaga && EnRangoDeDisparo(distanciaZ))
        {
            temporizadorEnfriamiento -= Time.deltaTime;
            if (temporizadorEnfriamiento <= 0f)
            {
                StartCoroutine(DispararRafaga());
            }
        }
    }

    private bool EnRangoDeDisparo(float distanciaZ)
    {
        return distanciaZ > distanciaMinimaDisparo && distanciaZ <= distanciaMaximaDisparo;
    }

    IEnumerator DispararRafaga()
    {
        disparandoRafaga = true;

        for (int i = 0; i < balasPorRafaga; i++)
        {
            if (jugador == null) break;

            float distanciaZ = transform.position.z - jugador.position.z;
            if (!EnRangoDeDisparo(distanciaZ)) break;

            DispararUnaBala();
            yield return new WaitForSeconds(intervaloEntreBalas);
        }

        temporizadorEnfriamiento = tiempoEnfriamiento;
        disparandoRafaga = false;
    }

    void DispararUnaBala()
    {
        if (balaEnemigaPrefab == null || jugador == null) return;

        // PuntoDisparo estaba en la base de la torreta (dentro del tejado del edificio).
        // Si está en la base, disparamos desde la cabeza para que la bala no nazca dentro del edificio.
        Vector3 origen = cabezaTorreta.position;
        if (puntoDisparo != null && (puntoDisparo.position - transform.position).sqrMagnitude > 0.01f)
            origen = puntoDisparo.position;

        GameObject bala = Instantiate(balaEnemigaPrefab, origen, Quaternion.identity);
        bala.transform.LookAt(BalaEnemiga.CentroJugador());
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
            porChoque ? AnimacionMuerteEnemigo.Tipo.Inmediata : AnimacionMuerteEnemigo.Tipo.Torreta,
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