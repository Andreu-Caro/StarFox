using UnityEngine;

// Collider del hueco de una PuertaBlindada. Recibe los disparos y las bombas y se los pasa a la puerta.
// Lo crea PuertaBlindada por código: no hace falta añadirlo a mano.
// (Va en un objeto aparte para que los disparos al marco de la puerta no cuenten.)
public class ZonaImpactoPuerta : MonoBehaviour, IDaniable
{
    [HideInInspector] public PuertaBlindada puerta;

    public void RecibirDanio(int cantidad)
    {
        if (puerta == null) return;

        // El punto exacto del impacto no llega por IDaniable: usamos un punto al azar sobre la puerta
        Collider c = GetComponent<Collider>();
        Vector3 punto = c != null
            ? c.bounds.center + Vector3.Scale(Random.insideUnitSphere, c.bounds.extents * 0.6f)
            : transform.position;

        puerta.RecibirImpacto(cantidad, punto);
    }
}
