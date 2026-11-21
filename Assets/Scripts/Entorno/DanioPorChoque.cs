using UnityEngine;

public class DanioPorChoque : MonoBehaviour
{
    public int danioChoque = 25;
    public GameObject efectoChispasPrefab; // Opcional para Semana 4

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.SendMessage("RecibirDani", danioChoque, SendMessageOptions.DontRequireReceiver);

            if (efectoChispasPrefab != null)
            {
                Instantiate(efectoChispasPrefab, other.transform.position, Quaternion.identity);
            }
        }
    }
}