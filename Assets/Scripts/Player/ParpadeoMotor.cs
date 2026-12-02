using UnityEngine;

public class ParpadeoMotor : MonoBehaviour
{
    public float velocidadParpadeo = 18f;
    [Range(0f, 1f)] public float intensidadMinima = 0.35f;
    [Range(0.1f, 2f)] public float escalaMaxima = 1.15f;

    private Vector3 escalaBase;
    private Renderer[] renderers;
    private MaterialPropertyBlock mpb;

    void Awake()
    {
        escalaBase = transform.localScale;
        renderers = GetComponentsInChildren<Renderer>(true);
        mpb = new MaterialPropertyBlock();
    }

    void Update()
    {
        float onda = (Mathf.Sin(Time.time * velocidadParpadeo) + 1f) * 0.5f;
        float factor = Mathf.Lerp(intensidadMinima, 1f, onda);

        transform.localScale = escalaBase * Mathf.Lerp(1f, escalaMaxima, onda);

        if (renderers == null) return;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);

            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
            {
                Color c = r.sharedMaterial.GetColor("_BaseColor");
                c.a = factor;
                mpb.SetColor("_BaseColor", c);
            }

            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color"))
            {
                Color c = r.sharedMaterial.GetColor("_Color");
                c.a = factor;
                mpb.SetColor("_Color", c);
            }

            r.SetPropertyBlock(mpb);
        }
    }
}