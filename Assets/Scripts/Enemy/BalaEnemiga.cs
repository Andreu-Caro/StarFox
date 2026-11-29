using UnityEngine;

public class BalaEnemiga : MonoBehaviour
{
    public float velocidad = 45f;
    public int danio = 10;
    public float tiempoVida = 5f;
    public GameObject efectoImpactoPrefab; // Opcional: chispas al chocar

    private Transform jugador;

    void Awake()
    {
        // El prefab Red tenía Rigidbody dinámico con gravedad y collider sólido:
        // la bala caía y OnTriggerEnter nunca se llamaba contra la nave (que tampoco es trigger).
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            c.isTrigger = true;
        }
    }

    void Start()
    {
        MoveShip nave = FindFirstObjectByType<MoveShip>();
        if (nave != null)
        {
            jugador = nave.transform;
        }
        else
        {
            GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
            if (objJugador != null)
                jugador = objJugador.transform;
        }

        // Se autodestruye tras unos segundos si no golpea nada
        Destroy(gameObject, tiempoVida);
    }

    void Update()
    {
        // Avanza recto hacia donde la orientó el LookAt() del enemigo al dispararla
        transform.Translate(Vector3.forward * velocidad * Time.deltaTime);

        // En cuanto la bala rebasa la nave en Z, se elimina antes de entrar en el plano de la cámara
        if (jugador != null && transform.position.z < jugador.position.z - 1f)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponentInParent<SistemaEscudoYVidas>() != null)
        {
            SistemaEscudoYVidas salud = other.GetComponentInParent<SistemaEscudoYVidas>();
            if (salud != null)
            {
                salud.RecibirDaño(danio);
            }

            if (efectoImpactoPrefab != null)
            {
                Instantiate(efectoImpactoPrefab, transform.position, Quaternion.identity);
            }

            Destroy(gameObject);
        }
        // Si choca contra un edificio u obstáculo del nivel, también desaparece
        else if (other.CompareTag("Obstacle") || other.CompareTag("Building"))
        {
            if (efectoImpactoPrefab != null)
            {
                Instantiate(efectoImpactoPrefab, transform.position, Quaternion.identity);
            }
            Destroy(gameObject);
        }
    }
}