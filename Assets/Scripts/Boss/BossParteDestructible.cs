using System.Collections;
using UnityEngine;

// Parte destruible del boss (ala, cañón, generador de escudo...).
// Mientras quede alguna en pie, el núcleo del boss recibe mucho menos daño.
// Ponedla como hija del boss, con su propio collider, y arrastradla al array partesBlindaje de BossFinal.
public class BossParteDestructible : MonoBehaviour, IDaniable
{
    [HideInInspector] public BossFinal boss;

    public int vida = 150;
    public int danioAlBossAlDestruirse = 60;   // Al romperse quita también un trozo de vida al núcleo
    public GameObject explosionPrefab;
    public Color colorGolpe = Color.white;
    public float duracionFlash = 0.06f;

    public bool Destruida { get; private set; }

    private Renderer[] renderers;
    private MaterialPropertyBlock mpb;
    private bool parpadeando = false;

    void Awake()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.isTrigger = true;

        renderers = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();

        if (boss == null) boss = GetComponentInParent<BossFinal>();
    }

    public void RecibirDanio(int cantidad)
    {
        if (Destruida) return;
        if (boss != null && !boss.PuedeRecibirDanio) return;

        vida -= cantidad;
        if (!parpadeando) StartCoroutine(Parpadeo());
        if (boss != null) boss.Golpeado(transform.position);

        if (vida <= 0) Romper();
    }

    private void Romper()
    {
        Destruida = true;

        if (explosionPrefab != null)
            Destroy(Instantiate(explosionPrefab, transform.position, Quaternion.identity), 4f);

        if (boss != null)
        {
            boss.ParteDestruida(this);
            boss.DanioDirecto(danioAlBossAlDestruirse, transform.position);
        }

        // La parte sale despedida girando antes de desaparecer (mejor que desaparecer sin más)
        StartCoroutine(SalirDespedida());
    }

    private IEnumerator SalirDespedida()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        transform.SetParent(null, true);
        Vector3 velocidad = (transform.position - (boss != null ? boss.transform.position : transform.position)).normalized * 8f + Vector3.up * 6f;
        Vector3 giro = Random.onUnitSphere * 540f;
        Vector3 escala = transform.localScale;

        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.deltaTime;
            velocidad += Vector3.down * 20f * Time.deltaTime;
            transform.position += velocidad * Time.deltaTime;
            transform.Rotate(giro * Time.deltaTime, Space.World);
            transform.localScale = Vector3.Lerp(escala, Vector3.zero, t / 1.2f);
            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator Parpadeo()
    {
        parpadeando = true;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", colorGolpe);
            mpb.SetColor("_Color", colorGolpe);
            r.SetPropertyBlock(mpb);
        }

        yield return new WaitForSeconds(duracionFlash);

        foreach (Renderer r in renderers)
            if (r != null) r.SetPropertyBlock(null);
        parpadeando = false;
    }
}
