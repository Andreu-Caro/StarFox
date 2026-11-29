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

        Vector3 origen = (puntoDisparo != null) ? puntoDisparo.position : cabezaTorreta.position;
        GameObject bala = Instantiate(balaEnemigaPrefab, origen, Quaternion.identity);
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
    }

    void Morir()
    {
        if (muerto) return;
        muerto = true;

        if (explosionPrefab != null)
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        if (sonidoExplosion != null)
            AudioSource.PlayClipAtPoint(sonidoExplosion, transform.position);

        SistemaDrops.Soltar(itemsDrop, probabilidadDrop, transform.position);

        Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (muerto) return;
        if (other.CompareTag("Player") || other.GetComponentInParent<SistemaEscudoYVidas>() != null)
        {
            SistemaEscudoYVidas saludJugador = other.GetComponentInParent<SistemaEscudoYVidas>();
            if (saludJugador != null)
                saludJugador.RecibirDaño(danioPorChoque);

            Morir();
        }
    }


}