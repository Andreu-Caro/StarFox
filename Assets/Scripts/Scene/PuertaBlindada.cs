using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Puerta blindada (estilo Star Fox 64): si se le dispara varias veces, se ilumina en blanco y sus hojas se abren
// hacia los lados, dejando libre el hueco central para pasar por dentro.
//
// MONTAJE: añadir este script a la raíz del prefab "Puertas" (la que tiene el BoxCollider).
// - Divide el BoxCollider grande en: pared izquierda, pared derecha, dintel (arriba) y la puerta (el hueco).
//   Solo la puerta recibe disparos, y su collider se desactiva al abrirse.
// - Las hojas se buscan por nombre (Mesh6/Mesh7 izquierda, Mesh4/Mesh5 derecha, las del modelo Doors.obj),
//   o se pueden arrastrar a mano en los campos "Hojas".
public class PuertaBlindada : MonoBehaviour
{
    [Header("Resistencia")]
    public int vida = 50;                                  // 5 disparos normales, 3 con láser mejorado, 1 bomba

    [Header("Hojas de la puerta")]
    public Transform[] hojasIzquierda;
    public Transform[] hojasDerecha;
    public string[] nombresHojasIzquierda = { "Mesh6", "Mesh7" };
    public string[] nombresHojasDerecha = { "Mesh4", "Mesh5" };
    [Range(0.2f, 1.2f)] public float fraccionApertura = 0.95f;   // Cuánto se desplazan (1 = su propio ancho)
    public float duracionApertura = 1.2f;

    [Header("Colliders (proporciones del modelo Doors.obj)")]
    public bool dividirCollider = true;
    [Range(0.1f, 1f)] public float anchoHueco = 0.74f;     // Ancho del hueco respecto al ancho total
    [Range(0.1f, 1f)] public float altoHueco = 0.76f;      // Alto del hueco respecto al alto total
    [Range(0.02f, 0.5f)] public float grosorPuerta = 0.1f; // Grosor de la puerta respecto a la profundidad (va en la cara frontal)

    [Header("Iluminación antes de abrirse")]
    public Material materialDestello;                      // Recomendado: material blanco con emisión (el mismo que el del boss)
    public Color colorDestello = new Color(2.5f, 2.5f, 2.5f, 1f);  // Si no hay material: tinte muy brillante
    public float duracionAviso = 0.8f;
    public int parpadeos = 4;

    [Header("Sonido (opcional, si no usa los del GestorAudio)")]
    public AudioClip sonidoActivada;
    public AudioClip sonidoAbriendo;

    [Header("Aviso de la escuadrilla (solo la primera puerta)")]
    public bool avisarConDialogo = true;
    public string personajeAviso = "Peppy";
    public string textoAviso = "¡Dispara varias veces a las puertas para abrirlas y pasar por dentro!";
    public float distanciaAviso = 110f;

    public bool Abierta { get; private set; }

    private static bool avisoDado = false;

    private int vidaActual;
    private bool abriendo = false;
    private BoxCollider colliderPuerta;
    private Transform jugador;
    private readonly List<Renderer> renderersHojas = new List<Renderer>();
    private readonly Dictionary<Renderer, Material[]> materialesOriginales = new Dictionary<Renderer, Material[]>();
    private MaterialPropertyBlock mpb;
    private Coroutine rutinaFlash;

    void Awake()
    {
        vidaActual = vida;
        mpb = new MaterialPropertyBlock();

        if (hojasIzquierda == null || hojasIzquierda.Length == 0) hojasIzquierda = BuscarPorNombre(nombresHojasIzquierda);
        if (hojasDerecha == null || hojasDerecha.Length == 0) hojasDerecha = BuscarPorNombre(nombresHojasDerecha);

        foreach (Transform h in Hojas())
            foreach (Renderer r in h.GetComponentsInChildren<Renderer>())
            {
                renderersHojas.Add(r);
                materialesOriginales[r] = r.sharedMaterials;
            }

        if (hojasIzquierda.Length == 0 && hojasDerecha.Length == 0)
            Debug.LogWarning($"PuertaBlindada ({name}): no se han encontrado las hojas. Asígnalas a mano en el Inspector.");

        if (dividirCollider) DividirCollider();
    }

    void Start()
    {
        SistemaEscudoYVidas s = FindFirstObjectByType<SistemaEscudoYVidas>();
        if (s != null) jugador = s.transform;
    }

    void Update()
    {
        // La primera vez que el jugador se acerca a una puerta, la escuadrilla le explica qué hacer
        if (!avisoDado && avisarConDialogo && jugador != null && !Abierta)
        {
            float distancia = transform.position.z - jugador.position.z;
            if (distancia > 0f && distancia < distanciaAviso)
            {
                avisoDado = true;
                SistemaDialogos.Decir(personajeAviso, textoAviso, 2f);
            }
        }
    }

    // ================================================================== Daño

    // Lo llama ZonaImpactoPuerta (el collider del hueco) cuando recibe un disparo o una bomba
    public void RecibirImpacto(int cantidad, Vector3 punto)
    {
        if (Abierta || abriendo) return;

        vidaActual -= cantidad;

        // Feedback de cada impacto: destello breve, chispas y golpe metálico
        Flash(0.06f);
        EfectosVisuales.Chispas(punto, EfectosVisuales.ColorMetal, 8, 10f, 0.22f);
        GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.golpeEnemigo : null, punto, 0.7f);

        if (vidaActual <= 0) StartCoroutine(Abrir());
    }

    public Vector3 CentroPuerta()
    {
        return colliderPuerta != null ? colliderPuerta.bounds.center : transform.position;
    }

    // ================================================================== Apertura

    private IEnumerator Abrir()
    {
        abriendo = true;
        Vector3 centro = CentroPuerta();

        // 1. Aviso: las hojas parpadean en blanco (como el boss se ilumina en rojo antes de atacar)
        GestorAudio.Sonar(sonidoActivada, GestorAudio.Instancia != null ? GestorAudio.Instancia.puertaActivada : null, centro);
        float porParpadeo = duracionAviso / Mathf.Max(1, parpadeos * 2);
        for (int i = 0; i < parpadeos; i++)
        {
            AplicarDestello(true);
            yield return new WaitForSeconds(porParpadeo);
            AplicarDestello(false);
            yield return new WaitForSeconds(porParpadeo);
        }

        // 2. Se libera el paso y las hojas se deslizan hacia los lados
        if (colliderPuerta != null) colliderPuerta.enabled = false;
        GestorAudio.Sonar(sonidoAbriendo, GestorAudio.Instancia != null ? GestorAudio.Instancia.puertaAbriendo : null, centro);
        EfectosVisuales.ChispasDireccionales(centro + Vector3.down * 2f, Vector3.up, EfectosVisuales.ColorChispa, 24, 10f);
        EfectosVisuales.Destello(centro, Color.white, 6f, 0.2f);
        EfectosVisuales.Sacudir(0.2f, centro, 70f);

        List<Transform> hojas = new List<Transform>();
        List<Vector3> inicio = new List<Vector3>();
        List<Vector3> desplazamiento = new List<Vector3>();
        PrepararHojas(hojasIzquierda, centro, hojas, inicio, desplazamiento);
        PrepararHojas(hojasDerecha, centro, hojas, inicio, desplazamiento);

        float t = 0f;
        while (t < duracionApertura)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duracionApertura);
            for (int i = 0; i < hojas.Count; i++)
                if (hojas[i] != null) hojas[i].localPosition = inicio[i] + desplazamiento[i] * k;
            yield return null;
        }

        Abierta = true;
        abriendo = false;
    }

    // Calcula hacia dónde se mueve cada hoja: hacia su lado (izquierda o derecha del centro), tanto como su ancho
    private void PrepararHojas(Transform[] grupo, Vector3 centro, List<Transform> hojas, List<Vector3> inicio, List<Vector3> desplazamiento)
    {
        if (grupo == null || grupo.Length == 0) return;

        Bounds b = new Bounds();
        bool primero = true;
        foreach (Transform h in grupo)
        {
            if (h == null) continue;
            foreach (Renderer r in h.GetComponentsInChildren<Renderer>())
            {
                if (primero) { b = r.bounds; primero = false; }
                else b.Encapsulate(r.bounds);
            }
        }
        if (primero) return;

        float lado = Mathf.Sign(Vector3.Dot(b.center - centro, transform.right));
        if (lado == 0f) lado = 1f;
        float ancho = Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(transform.right.x), Mathf.Abs(transform.right.y), Mathf.Abs(transform.right.z))));
        Vector3 desplazamientoMundo = transform.right * lado * ancho * fraccionApertura;

        foreach (Transform h in grupo)
        {
            if (h == null) continue;
            hojas.Add(h);
            inicio.Add(h.localPosition);
            // Pasamos el desplazamiento al espacio del padre de la hoja (así funciona aunque la puerta se mueva o esté escalada)
            desplazamiento.Add(h.parent != null ? h.parent.InverseTransformVector(desplazamientoMundo) : desplazamientoMundo);
        }
    }

    // ================================================================== Destello

    private void Flash(float duracion)
    {
        if (rutinaFlash != null) StopCoroutine(rutinaFlash);
        rutinaFlash = StartCoroutine(FlashRutina(duracion));
    }

    private IEnumerator FlashRutina(float duracion)
    {
        AplicarDestello(true);
        yield return new WaitForSeconds(duracion);
        AplicarDestello(false);
        rutinaFlash = null;
    }

    private void AplicarDestello(bool activo)
    {
        foreach (Renderer r in renderersHojas)
        {
            if (r == null) continue;

            if (materialDestello != null)
            {
                if (activo)
                {
                    Material[] mats = new Material[materialesOriginales[r].Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = materialDestello;
                    r.sharedMaterials = mats;
                }
                else
                {
                    r.sharedMaterials = materialesOriginales[r];
                }
            }
            else if (activo)
            {
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", colorDestello);
                mpb.SetColor("_Color", colorDestello);
                r.SetPropertyBlock(mpb);
            }
            else
            {
                r.SetPropertyBlock(null);
            }
        }
    }

    // ================================================================== Colliders

    // Sustituye el BoxCollider grande por 4 cajas: dos paredes, el dintel y la puerta.
    private void DividirCollider()
    {
        BoxCollider original = GetComponent<BoxCollider>();
        if (original == null)
        {
            Debug.LogWarning($"PuertaBlindada ({name}): no hay BoxCollider en la raíz para dividir.");
            return;
        }

        Vector3 c = original.center;
        Vector3 s = original.size;
        float xMin = c.x - s.x * 0.5f, xMax = c.x + s.x * 0.5f;
        float yMin = c.y - s.y * 0.5f, yMax = c.y + s.y * 0.5f;
        float zMin = c.z - s.z * 0.5f, zMax = c.z + s.z * 0.5f;

        float medioHueco = s.x * anchoHueco * 0.5f;
        float yHueco = yMin + s.y * altoHueco;
        float grosor = s.z * grosorPuerta;

        CrearCaja("Col_ParedIzquierda", new Vector3((xMin + (c.x - medioHueco)) * 0.5f, c.y, c.z),
                  new Vector3((c.x - medioHueco) - xMin, s.y, s.z), original);
        CrearCaja("Col_ParedDerecha", new Vector3((xMax + (c.x + medioHueco)) * 0.5f, c.y, c.z),
                  new Vector3(xMax - (c.x + medioHueco), s.y, s.z), original);
        CrearCaja("Col_Dintel", new Vector3(c.x, (yHueco + yMax) * 0.5f, c.z),
                  new Vector3(medioHueco * 2f, yMax - yHueco, s.z), original);

        // La puerta: una losa en la cara frontal del hueco (la cara frontal es la Z mayor del modelo)
        colliderPuerta = CrearCaja("Col_Puerta", new Vector3(c.x, (yMin + yHueco) * 0.5f, zMax - grosor * 0.5f),
                                   new Vector3(medioHueco * 2f, yHueco - yMin, grosor), original);
        ZonaImpactoPuerta zona = colliderPuerta.gameObject.AddComponent<ZonaImpactoPuerta>();
        zona.puerta = this;

        original.enabled = false;
    }

    private BoxCollider CrearCaja(string nombre, Vector3 centro, Vector3 tamano, BoxCollider referencia)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        go.tag = gameObject.tag;
        go.layer = gameObject.layer;

        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.center = centro;
        bc.size = tamano;
        bc.isTrigger = referencia.isTrigger;
        bc.sharedMaterial = referencia.sharedMaterial;
        return bc;
    }

    private Transform[] BuscarPorNombre(string[] nombres)
    {
        List<Transform> lista = new List<Transform>();
        if (nombres == null) return lista.ToArray();

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            foreach (string n in nombres)
                if (t.name == n) lista.Add(t);
        return lista.ToArray();
    }

    private IEnumerable<Transform> Hojas()
    {
        foreach (Transform h in hojasIzquierda) if (h != null) yield return h;
        foreach (Transform h in hojasDerecha) if (h != null) yield return h;
    }
}
