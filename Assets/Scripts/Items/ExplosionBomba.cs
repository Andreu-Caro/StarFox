using System.Collections;
using UnityEngine;

public class ExplosionBomba : MonoBehaviour
{
    [Header("Tiempos")]
    public float duracionTotal = 2.5f;                       // Duración completa de la animación (segundos)
    [Range(0.05f, 0.6f)] public float parteCrecer = 0.3f;    // Fracción de la duración que dedica a crecer
    [Range(0f, 0.4f)] public float parteMantener = 0.1f;     // Fracción que se mantiene al tamaño máximo

    [Header("Tamaño")]
    public Vector3 maxScale = new Vector3(1f, 1f, 1f);
    [Range(0.01f, 2f)] public float factorTamano = 0.3f;
    public bool sincronizarConRadio = false;
    [Tooltip("Al llamar a ConfigurarRadio: escala = radio * 2 * este valor (1 = igual que la zona de daño)")]
    public float multiplicadorRadio = 0.4f;

    [Header("Desvanecido")]
    public bool desvanecer = true;         // Baja el alfa mientras se encoge (el material debe ser Transparent/Additive)

    public ParticleSystem trailingParticlesPrefab;

    [HideInInspector] public float growDuration;
    [HideInInspector] public float holdDuration;
    [HideInInspector] public float shrinkDuration;
    private MeshRenderer[] renderers;
    private MaterialPropertyBlock mpb;

    public void ConfigurarRadio(float radio)
    {
        if (!sincronizarConRadio) return; // por defecto se usa maxScale tal cual
        maxScale = Vector3.one * (radio * 2f * multiplicadorRadio);
    }

    void Start()
    {
        growDuration = duracionTotal * parteCrecer;
        holdDuration = duracionTotal * parteMantener;
        shrinkDuration = Mathf.Max(0.05f, duracionTotal - growDuration - holdDuration);
        renderers = GetComponentsInChildren<MeshRenderer>(true);
        mpb = new MaterialPropertyBlock();
        StartCoroutine(AnimateExplosion());
    }

    private IEnumerator AnimateExplosion()
    {
        Vector3 escalaFinal = maxScale * factorTamano;
        transform.localScale = Vector3.zero;
        AplicarAlfa(1f);

        float t = 0f;
        while (t < growDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, growDuration));
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            transform.localScale = Vector3.LerpUnclamped(Vector3.zero, escalaFinal, ease);
            yield return null;
        }
        transform.localScale = escalaFinal;

        if (holdDuration > 0f)
            yield return new WaitForSeconds(holdDuration);

        t = 0f;
        while (t < shrinkDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, shrinkDuration));
            float factor = Mathf.SmoothStep(1f, 0f, k);
            transform.localScale = escalaFinal * factor;
            if (desvanecer) AplicarAlfa(1f - k);
            yield return null;
        }

        if (trailingParticlesPrefab != null)
        {
            ParticleSystem p = Instantiate(trailingParticlesPrefab, transform.position, Quaternion.identity);
            Destroy(p.gameObject, 2f);
        }

        Destroy(gameObject);
    }

    private void AplicarAlfa(float alfa)
    {
        if (!desvanecer || renderers == null) return;

        foreach (MeshRenderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);

            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
            {
                Color c = r.sharedMaterial.GetColor("_BaseColor");
                c.a *= alfa;
                mpb.SetColor("_BaseColor", c);
            }

            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color"))
            {
                Color c = r.sharedMaterial.GetColor("_Color");
                c.a *= alfa;
                mpb.SetColor("_Color", c);
            }

            r.SetPropertyBlock(mpb);
        }
    }
}