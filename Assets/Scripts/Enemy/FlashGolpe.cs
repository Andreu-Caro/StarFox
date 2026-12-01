using System.Collections;
using UnityEngine;

// Feedback al recibir un impacto: el enemigo se tiñe de color un instante y "late" (crece un poco).
// Se añade solo la primera vez que se llama a FlashGolpe.Flash(gameObject).
public class FlashGolpe : MonoBehaviour
{
    public static Color colorPorDefecto = new Color(1f, 0.35f, 0.3f);

    private Renderer[] renderers;
    private MaterialPropertyBlock mpb;
    private Vector3 escalaBase;
    private Coroutine rutina;

    public static void Flash(GameObject objetivo, float duracion = 0.08f)
    {
        if (objetivo == null) return;

        FlashGolpe f = objetivo.GetComponent<FlashGolpe>();
        if (f == null) f = objetivo.AddComponent<FlashGolpe>();
        f.Lanzar(duracion, colorPorDefecto);
    }

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
        escalaBase = transform.localScale;
    }

    public void Lanzar(float duracion, Color color)
    {
        if (!isActiveAndEnabled) return;
        if (rutina != null)
        {
            StopCoroutine(rutina);
            Restaurar();
        }
        rutina = StartCoroutine(Parpadeo(duracion, color));
    }

    private IEnumerator Parpadeo(float duracion, Color color)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", color);  // URP
            mpb.SetColor("_Color", color);      // Built-in
            r.SetPropertyBlock(mpb);
        }
        transform.localScale = escalaBase * 1.15f;

        yield return new WaitForSeconds(duracion);

        Restaurar();
        rutina = null;
    }

    public void Restaurar()
    {
        foreach (Renderer r in renderers)
            if (r != null) r.SetPropertyBlock(null);
        transform.localScale = escalaBase;
    }
}
