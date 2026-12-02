using System.Collections;
using UnityEngine;

// Parte destruible del boss (ala, brazo, cañón...).
// Mientras quede alguna en pie, el núcleo del boss recibe mucho menos daño.
// Ponedla en el objeto que tiene el collider de la parte y arrastradla al array partesBlindaje de BossFinal.
// Si la parte visual está formada por varias mallas (p. ej. los brazos de Granga: Mesh15-18),
// arrastrad las demás mallas a "piezasExtra" para que parpadeen y salgan despedidas juntas.
public class BossParteDestructible : MonoBehaviour, IDaniable
{
    [HideInInspector] public BossFinal boss;

    public int vida = 150;
    public int danioAlBossAlDestruirse = 60;   // Al romperse quita también un trozo de vida al núcleo
    public GameObject explosionPrefab;
    public GameObject[] piezasExtra;           // Otras mallas que forman parte de esta pieza
    public Color colorGolpe = Color.white;
    public float duracionFlash = 0.06f;

    public bool Destruida { get; private set; }
    public bool TieneCollider => colliders != null && colliders.Length > 0;

    private System.Collections.Generic.List<GameObject> piezasAgregadas = new System.Collections.Generic.List<GameObject>();
    private Renderer[] renderers;
    private Collider[] colliders;
    private MaterialPropertyBlock mpb;
    private bool parpadeando = false;

    void Awake()
    {
        colliders = GetComponentsInChildren<Collider>();
        foreach (Collider c in colliders)
            c.isTrigger = true;

        System.Collections.Generic.List<Renderer> lista = new System.Collections.Generic.List<Renderer>(GetComponentsInChildren<Renderer>());
        if (piezasExtra != null)
            foreach (GameObject g in piezasExtra)
                if (g != null) lista.AddRange(g.GetComponentsInChildren<Renderer>());
        renderers = lista.ToArray();

        mpb = new MaterialPropertyBlock();

        if (boss == null) boss = GetComponentInParent<BossFinal>();
    }

    // Une otra malla a esta parte (la usa BossFinal con las partes que no tienen collider):
    // parpadeará y saldrá despedida junto con esta.
    public void AgregarPieza(GameObject pieza)
    {
        if (pieza == null || pieza == gameObject) return;
        piezasAgregadas.Add(pieza);

        System.Collections.Generic.List<Renderer> lista = new System.Collections.Generic.List<Renderer>(renderers);
        lista.AddRange(pieza.GetComponentsInChildren<Renderer>());
        renderers = lista.ToArray();
    }

    public Vector3 CentroVisual()
    {
        Renderer r = GetComponentInChildren<Renderer>();
        return r != null ? r.bounds.center : transform.position;
    }

    // Centro real de la pieza. Las mallas importadas de .obj tienen el pivote en el origen del modelo
    // (los pies del boss), así que usamos el centro del collider para explosiones y efectos.
    private Vector3 Centro()
    {
        if (colliders != null && colliders.Length > 0 && colliders[0] != null)
            return colliders[0].bounds.center;
        return transform.position;
    }

    public void RecibirDanio(int cantidad)
    {
        if (Destruida) return;
        if (boss != null && !boss.PuedeRecibirDanio) return;

        vida -= cantidad;
        if (!parpadeando) StartCoroutine(Parpadeo());
        if (boss != null) boss.Golpeado(Centro());

        if (vida <= 0) Romper();
    }

    private void Romper()
    {
        Destruida = true;
        Vector3 centro = Centro();

        if (explosionPrefab != null)
            Destroy(Instantiate(explosionPrefab, centro, Quaternion.identity), 4f);

        EfectosVisuales.Explosion(centro, 2f);
        EfectosVisuales.Sacudir(0.5f);

        if (boss != null)
        {
            boss.ParteDestruida(this);
            boss.DanioDirecto(danioAlBossAlDestruirse, centro);
        }

        // La parte sale despedida girando antes de desaparecer (mejor que desaparecer sin más)
        StartCoroutine(SalirDespedida(centro));
    }

    private IEnumerator SalirDespedida(Vector3 centro)
    {
        foreach (Collider c in colliders) if (c != null) c.enabled = false;

        // Creamos un pivote en el centro de la pieza para que gire sobre sí misma
        // (y no alrededor de los pies del boss) y colgamos de él todas las mallas de la pieza
        Transform pivote = new GameObject(name + "_Despedida").transform;
        pivote.position = centro;
        transform.SetParent(pivote, true);
        if (piezasExtra != null)
            foreach (GameObject g in piezasExtra)
                if (g != null) g.transform.SetParent(pivote, true);
        foreach (GameObject g in piezasAgregadas)
            if (g != null) g.transform.SetParent(pivote, true);

        Vector3 origen = boss != null ? boss.transform.position + Vector3.up * (centro.y - boss.transform.position.y) : centro;
        Vector3 haciaFuera = centro - origen;
        if (haciaFuera.sqrMagnitude < 0.01f) haciaFuera = Random.onUnitSphere;
        Vector3 velocidad = haciaFuera.normalized * 10f + Vector3.up * 8f;
        Vector3 giro = Random.onUnitSphere * 400f;
        Vector3 escala = pivote.localScale;

        float t = 0f;
        while (t < 1.5f)
        {
            t += Time.deltaTime;
            velocidad += Vector3.down * 25f * Time.deltaTime;
            pivote.position += velocidad * Time.deltaTime;
            pivote.Rotate(giro * Time.deltaTime, Space.World);
            pivote.localScale = Vector3.Lerp(escala, Vector3.zero, t / 1.5f);
            yield return null;
        }

        Destroy(pivote.gameObject);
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
