using UnityEngine;

// Sacudida de cámara basada en "trauma" (cuanto más fuerte el golpe, más tiembla y más tarda en calmarse).
// Solo gira la cámara unos grados después de que CameraController la coloque, así no altera su seguimiento.
// No hace falta ponerlo a mano: SacudidaCamara.Sacudir() lo añade a la Main Camera la primera vez.
[DefaultExecutionOrder(1000)]   // Se ejecuta después de CameraController
public class SacudidaCamara : MonoBehaviour
{
    public float anguloMaximo = 4f;      // Grados máximos de temblor con trauma = 1
    public float frecuencia = 25f;       // Rapidez del temblor
    public float recuperacion = 1.6f;    // Trauma que se pierde por segundo

    private float trauma = 0f;
    private float semilla;
    private Quaternion ultimoOffset = Quaternion.identity;
    private Quaternion ultimaRotacionAplicada;
    private bool aplicado = false;

    public static void Sacudir(float cantidad)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        SacudidaCamara s = cam.GetComponent<SacudidaCamara>();
        if (s == null) s = cam.gameObject.AddComponent<SacudidaCamara>();
        s.trauma = Mathf.Clamp01(s.trauma + cantidad);
    }

    void Awake()
    {
        semilla = Random.Range(0f, 100f);
    }

    void LateUpdate()
    {
        // Si nadie ha vuelto a fijar la rotación desde el frame anterior, deshacemos nuestro giro
        if (aplicado && transform.rotation == ultimaRotacionAplicada)
            transform.rotation = transform.rotation * Quaternion.Inverse(ultimoOffset);
        aplicado = false;

        if (trauma <= 0f) return;

        float fuerza = trauma * trauma;   // Curva cuadrática: los golpes pequeños apenas tiemblan
        float t = Time.time * frecuencia;
        float pitch = (Mathf.PerlinNoise(semilla, t) - 0.5f) * 2f * anguloMaximo * fuerza;
        float yaw = (Mathf.PerlinNoise(semilla + 10f, t) - 0.5f) * 2f * anguloMaximo * fuerza;
        float roll = (Mathf.PerlinNoise(semilla + 20f, t) - 0.5f) * 2f * anguloMaximo * fuerza;

        ultimoOffset = Quaternion.Euler(pitch, yaw, roll);
        transform.rotation = transform.rotation * ultimoOffset;
        ultimaRotacionAplicada = transform.rotation;
        aplicado = true;

        trauma = Mathf.Max(0f, trauma - recuperacion * Time.deltaTime);
    }
}
