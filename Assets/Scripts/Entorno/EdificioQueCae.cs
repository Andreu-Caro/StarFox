using UnityEngine;

public class EdificioQueCae : MonoBehaviour
{
    [Header("Activación")]
    public float distanciaActivacion = 55f; // A 10 u/s empieza a caer 5,5 s antes de llegar

    [Header("Movimiento de Caída")]
    public float duracionCaida = 1.6f;      // Tiempo que tarda en tumbarse
    public float anguloCaida = 90f;         // 90° para quedar tumbado sobre la carretera

    [Header("Opcional: Sonido")]
    public AudioSource sonidoDerrumbe;

    private Transform jugador;
    private Quaternion rotacionInicial;
    private Quaternion rotacionFinal;
    private bool cayendo = false;
    private bool caido = false;
    private float temporizador = 0f;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            jugador = playerObj.transform;
        }
        else if (Camera.main != null)
        {
            jugador = Camera.main.transform;
        }

        rotacionInicial = transform.localRotation;

        float direccion = (transform.position.x >= 0f) ? 1f : -1f;
        rotacionFinal = rotacionInicial * Quaternion.Euler(0f, 0f, anguloCaida * direccion);
    }

    void Update()
    {
        if (jugador == null) return;

        float distanciaZ = transform.position.z - jugador.position.z;

        if ((cayendo || caido) && distanciaZ > distanciaActivacion + 15f)
        {
            cayendo = false;
            caido = false;
            temporizador = 0f;
            transform.localRotation = rotacionInicial;
            return;
        }

        if (!cayendo && !caido && distanciaZ > 0f && distanciaZ <= distanciaActivacion)
        {
            cayendo = true;
            if (sonidoDerrumbe != null)
            {
                sonidoDerrumbe.Play();
            }
        }

        if (cayendo)
        {
            temporizador += Time.deltaTime;
            float t = Mathf.Clamp01(temporizador / duracionCaida);
            float curvaGravedad = t * t; // Empieza despacio y golpea fuerte al final

            transform.localRotation = Quaternion.Slerp(rotacionInicial, rotacionFinal, curvaGravedad);

            if (t >= 1f)
            {
                cayendo = false;
                caido = true;
            }
        }
    }
}