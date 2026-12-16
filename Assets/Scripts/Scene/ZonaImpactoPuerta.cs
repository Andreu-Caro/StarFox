using UnityEngine;

public class ZonaImpactoPuerta : MonoBehaviour, IDaniable
{
    [HideInInspector] public PuertaBlindada puerta;

    public void RecibirDanio(int cantidad)
    {
        if (puerta == null) return;

        Collider c = GetComponent<Collider>();
        Vector3 punto = c != null
            ? c.bounds.center + Vector3.Scale(Random.insideUnitSphere, c.bounds.extents * 0.6f)
            : transform.position;

        puerta.RecibirImpacto(cantidad, punto);
    }
}
