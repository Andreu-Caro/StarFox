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
    private float altura = 10f;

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

        Renderer r = GetComponentInChildren<Renderer>();
        if (r != null) altura = r.bounds.size.y;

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
            else
            {
                GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.edificioCayendo : null, transform.position, 0.8f);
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

                // Golpe contra el suelo: chispas, polvo y temblor (añadido por AG)
                Vector3 impacto = transform.position + transform.up * altura * 0.85f;
                EfectosVisuales.ChispasDireccionales(impacto, Vector3.up, EfectosVisuales.ColorMetal, 24, 12f);
                EfectosVisuales.Destello(impacto, EfectosVisuales.ColorFuego, 5f, 0.15f);
                EfectosVisuales.Sacudir(0.35f, impacto, 90f);
                GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.edificioImpacto : null, impacto);
            }
        }
    }
}