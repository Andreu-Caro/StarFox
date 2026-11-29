using UnityEngine;

// Lógica común para que los enemigos (y el boss) suelten ítems al morir.
public static class SistemaDrops
{
    // Con probabilidad 'probabilidad' instancia uno de los 'items' (al azar) en 'posicion'.
    // Devuelve el ítem creado o null.
    public static GameObject Soltar(GameObject[] items, float probabilidad, Vector3 posicion)
    {
        if (items == null || items.Length == 0) return null;
        if (Random.value > probabilidad) return null;

        // Elegimos al azar entre los huecos que no estén vacíos
        int validos = 0;
        foreach (GameObject g in items) if (g != null) validos++;
        if (validos == 0) return null;

        int elegido = Random.Range(0, validos);
        foreach (GameObject g in items)
        {
            if (g == null) continue;
            if (elegido == 0) return Object.Instantiate(g, posicion, Quaternion.identity);
            elegido--;
        }
        return null;
    }
}
