using UnityEngine;

public class CheckpointVisual : MonoBehaviour
{
    [Header("Piezas del Aro")]
    public Transform anillo;       
    public Transform cartelTexto;  

    [Header("Animación")]
    public float velocidadGiroAnillo = 90f;
    public float amplitudFlotacion = 0.35f;
    public float velocidadFlotacion = 2.5f;

    [Header("Feedback al cruzar (opcional)")]
    public GameObject vfxCrucePrefab;      // Partículas/destello al atravesar el aro
    public float duracionVfx = 2f;

    private Vector3 posInicial;
    private bool activado = false;

    void Start()
    {
        posInicial = transform.localPosition;
    }

    void Update()
    {
        if (anillo != null)
        {
            anillo.Rotate(Vector3.forward * velocidadGiroAnillo * Time.deltaTime, Space.Self);
        }

        float offsetY = Mathf.Sin(Time.time * velocidadFlotacion) * amplitudFlotacion;
        transform.localPosition = posInicial + new Vector3(0f, offsetY, 0f);

        if (activado)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.zero, Time.deltaTime * 6f);
            if (transform.localScale.x < 0.05f)
            {
                gameObject.SetActive(false);
            }
        }
    }

    public void ActivarEfectoCruce()
    {
        if (activado) return;
        activado = true;
        velocidadGiroAnillo *= 4f;

        EfectosVisuales.Recogida(transform.position, EfectosVisuales.ColorEscudo, 2.5f);

        if (vfxCrucePrefab != null)
        {
            GameObject vfx = Instantiate(vfxCrucePrefab, transform.position, transform.rotation);
            Destroy(vfx, duracionVfx);
        }
    }
}