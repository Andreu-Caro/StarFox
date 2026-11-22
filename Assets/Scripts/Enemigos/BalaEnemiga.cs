using UnityEngine;

public class BalaEnemiga : MonoBehaviour
{
    public float velocidad = 45f;
    public int danio = 10;
    public float tiempoVida = 5f;
    public GameObject efectoImpactoPrefab; // Opcional: chispas al chocar

    void Start()
    {
        // Se autodestruye tras unos segundos si no golpea nada
        Destroy(gameObject, tiempoVida);
    }

    void Update()
    {
        // Avanza recto hacia donde la orientó el LookAt() del enemigo al dispararla
        transform.Translate(Vector3.forward * velocidad * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Avisa al jugador para que le reste escudo (si no está haciendo barrel roll)
            other.SendMessage("RecibirDanio", danio, SendMessageOptions.DontRequireReceiver);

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