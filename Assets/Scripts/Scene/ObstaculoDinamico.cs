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

    [Header("Feedback al golpear (opcional)")]
    public GameObject vfxImpactoPrefab;
    public AudioClip sonidoImpacto;

    private Vector3 posicionInicial;
    private float desfase;

    void Start()
    {
        posicionInicial = transform.position;
        desfase = Random.Range(0f, Mathf.PI * 2f); // Para que dos obstáculos iguales no se muevan sincronizados
    }

    void Update()
    {
        transform.Rotate(velocidadRotacion * Time.deltaTime);

        float desplazamiento = Mathf.Sin(Time.time * velocidadMovimiento + desfase) * distanciaMovimiento;
        transform.position = posicionInicial + (direccionMovimiento.normalized * desplazamiento);
    }

    // Antes se usaba SendMessage("RecibirDanio"), pero el método del jugador se llama RecibirDaño,
    // así que nunca hacía daño. Ahora llamamos directamente al sistema de escudo.
    void OnTriggerEnter(Collider other)
    {
        Golpear(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        Golpear(collision.collider);
    }

    private void Golpear(Collider other)
    {
        SistemaEscudoYVidas salud = other.GetComponentInParent<SistemaEscudoYVidas>();
        if (salud == null) return;

        // Si el obstáculo tiene tag Obstacle y collider sólido, SistemaEscudoYVidas ya aplica daño por choque;
        // la invulnerabilidad tras golpe evita que se cuente dos veces.
        salud.RecibirDaño(danio, other.ClosestPoint(transform.position));

        if (vfxImpactoPrefab != null)
            Destroy(Instantiate(vfxImpactoPrefab, other.ClosestPoint(transform.position), Quaternion.identity), 3f);

        if (sonidoImpacto != null)
            AudioSource.PlayClipAtPoint(sonidoImpacto, transform.position);
    }
}
