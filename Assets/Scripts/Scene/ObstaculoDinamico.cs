using UnityEngine;

public class ObstaculoDinamico : MonoBehaviour
{
    [Header("Movimiento lateral en el pasillo")]
    public Vector3 direccionMovimiento = Vector3.right; // Eje X
    public float distanciaMovimiento = 2f;              // Ajustado al pasillo [-2, 2]
    public float velocidadMovimiento = 2f;

    [Header("Rotación opcional")]
    public Vector3 velocidadRotacion = Vector3.zero;

    [Header("Daño")]
    public int danio = 20;

    private Vector3 posicionInicial;

    void Start()
    {
        posicionInicial = transform.position;
    }

    void Update()
    {
        transform.Rotate(velocidadRotacion * Time.deltaTime);

        float desplazamiento = Mathf.Sin(Time.time * velocidadMovimiento) * distanciaMovimiento;
        transform.position = posicionInicial + (direccionMovimiento.normalized * desplazamiento);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.SendMessage("RecibirDanio", danio, SendMessageOptions.DontRequireReceiver);
        }
    }
}