using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Barra de vida del boss (estilo Star Fox 64).
// - Aparece cuando se activa el boss: entra deslizándose y se llena de 0 al 100 %.
// - Al recibir daño, la barra baja al momento y una "estela" clara la sigue con retraso, para ver cuánto se ha quitado.
// - Marcas en los puntos de cambio de fase, parpadeo y temblor al recibir golpes y color rojo intermitente con poca vida.
// - Al derrotarlo se vacía y desaparece.
// Escucha los eventos de BossFinal y construye su propia interfaz: va en el prefab Managers.
public class BarraVidaBoss : MonoBehaviour
{
    [Header("Textos")]
    public string nombreBoss = "GRANGA";

    [Header("Posición (en una pantalla de 1920x1080)")]
    public Vector2 anclaje = new Vector2(1f, 1f);           // (1,1) = esquina superior derecha
    public Vector2 posicion = new Vector2(-60f, -70f);
    public Vector2 tamano = new Vector2(560f, 34f);

    [Header("Colores")]
    public Color colorLleno = new Color(1f, 0.55f, 0.1f);     // Naranja con mucha vida
    public Color colorBajo = new Color(1f, 0.12f, 0.1f);      // Rojo con poca vida
    public Color colorEstela = new Color(1f, 0.95f, 0.75f);
    public Color colorFondo = new Color(0.05f, 0.05f, 0.15f, 0.75f);
    public Color colorMarco = Color.white;
    [Range(0f, 1f)] public float umbralVidaBaja = 0.25f;

    [Header("Ritmo")]
    public float retrasoEstela = 0.35f;
    public float velocidadEstela = 0.6f;                      // Fracción de barra por segundo
    public TMP_FontAsset fuente;

    private CanvasGroup grupo;
    private RectTransform raiz, relleno, estela, contenedorBarra;
    private Image imgRelleno;
    private TextMeshProUGUI txtNombre;

    private float valorReal = 1f;      // Vida actual del boss (0..1)
    private float valorMostrado = 1f;  // Lo que enseña la barra principal
    private float valorEstela = 1f;
    private float tiempoUltimoGolpe = -10f;
    private float temblor = 0f;
    private bool activa = false;
    private Vector2 posicionBase;

    void Awake()
    {
        ConstruirUI();
    }

    void OnEnable()
    {
        BossFinal.OnBossActivado += AlActivarse;
        BossFinal.OnVidaCambiada += AlCambiarVida;
        BossFinal.OnBossDerrotado += AlDerrotar;
    }

    void OnDisable()
    {
        BossFinal.OnBossActivado -= AlActivarse;
        BossFinal.OnVidaCambiada -= AlCambiarVida;
        BossFinal.OnBossDerrotado -= AlDerrotar;
    }

    void Update()
    {
        if (!activa) return;

        // La estela clara baja con retraso hasta alcanzar a la barra principal
        if (Time.time - tiempoUltimoGolpe > retrasoEstela && valorEstela > valorMostrado)
            valorEstela = Mathf.MoveTowards(valorEstela, valorMostrado, velocidadEstela * Time.deltaTime);

        Ajustar(relleno, valorMostrado);
        Ajustar(estela, valorEstela);

        // Color: naranja → rojo, y parpadeo con poca vida
        Color c = Color.Lerp(colorBajo, colorLleno, Mathf.InverseLerp(umbralVidaBaja, 0.7f, valorMostrado));
        if (valorMostrado <= umbralVidaBaja && Mathf.Repeat(Time.time, 0.4f) < 0.2f)
            c = Color.Lerp(c, Color.white, 0.5f);
        // Destello blanco justo después de un golpe
        if (Time.time - tiempoUltimoGolpe < 0.06f) c = Color.white;
        imgRelleno.color = c;

        // Temblor al recibir golpes
        if (temblor > 0f)
        {
            temblor = Mathf.Max(0f, temblor - Time.deltaTime * 6f);
            contenedorBarra.anchoredPosition = Random.insideUnitCircle * 6f * temblor;
        }
        else
        {
            contenedorBarra.anchoredPosition = Vector2.zero;
        }
    }

    // ================================================================== Eventos del boss

    private void AlActivarse()
    {
        BossFinal boss = FindFirstObjectByType<BossFinal>();
        CrearMarcasDeFase(boss);

        valorReal = 1f;
        valorMostrado = 0f;
        valorEstela = 0f;
        activa = true;
        StopAllCoroutines();
        StartCoroutine(Entrada());
    }

    private void AlCambiarVida(float valor)
    {
        if (!activa) return;
        valorReal = Mathf.Clamp01(valor);

        if (valorReal < valorMostrado)
        {
            tiempoUltimoGolpe = Time.time;
            temblor = Mathf.Min(1f, temblor + 0.5f);
        }
        valorMostrado = valorReal;
    }

    private void AlDerrotar()
    {
        if (!activa) return;
        StopAllCoroutines();
        StartCoroutine(Salida());
    }

    // ================================================================== Animaciones

    private IEnumerator Entrada()
    {
        raiz.gameObject.SetActive(true);

        // Entra deslizándose desde fuera de la pantalla
        Vector2 fuera = posicionBase + new Vector2(anclaje.x > 0.5f ? 700f : -700f, 0f);
        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.4f), 3f);
            raiz.anchoredPosition = Vector2.Lerp(fuera, posicionBase, k);
            grupo.alpha = k;
            yield return null;
        }
        raiz.anchoredPosition = posicionBase;

        // Se llena de 0 hasta la vida real, como al presentar al enemigo
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t);
            valorMostrado = Mathf.Lerp(0f, valorReal, k);
            valorEstela = valorMostrado;
            yield return null;
        }
        valorMostrado = valorEstela = valorReal;
    }

    private IEnumerator Salida()
    {
        // Se vacía del todo, espera un momento y se desvanece
        valorMostrado = 0f;
        tiempoUltimoGolpe = Time.time;
        temblor = 1f;

        float t = 0f;
        while (t < 1.2f) { t += Time.deltaTime; yield return null; }

        t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            grupo.alpha = 1f - Mathf.Clamp01(t / 0.5f);
            yield return null;
        }

        activa = false;
        raiz.gameObject.SetActive(false);
    }

    // ================================================================== Interfaz

    private static void Ajustar(RectTransform rt, float valor)
    {
        rt.anchorMax = new Vector2(Mathf.Clamp01(valor), 1f);
    }

    private void CrearMarcasDeFase(BossFinal boss)
    {
        // Borra marcas anteriores (por si el boss se activa otra vez tras reaparecer)
        foreach (Transform hijo in contenedorBarra)
            if (hijo.name.StartsWith("MarcaFase")) Destroy(hijo.gameObject);

        if (boss == null) return;
        foreach (float umbral in new[] { boss.umbralFase2, boss.umbralFase3 })
        {
            if (umbral <= 0f || umbral >= 1f) continue;
            RectTransform marca = NuevoRect("MarcaFase", contenedorBarra);
            marca.anchorMin = new Vector2(umbral, 0f);
            marca.anchorMax = new Vector2(umbral, 1f);
            marca.pivot = new Vector2(0.5f, 0.5f);
            marca.sizeDelta = new Vector2(3f, 0f);
            marca.anchoredPosition = Vector2.zero;
            Image img = marca.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.7f);
            img.raycastTarget = false;
        }
    }

    private void ConstruirUI()
    {
        if (fuente == null) fuente = TMP_Settings.defaultFontAsset;

        GameObject goCanvas = new GameObject("UI_BarraBoss", typeof(RectTransform));
        goCanvas.transform.SetParent(transform, false);
        Canvas canvas = goCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;
        CanvasScaler cs = goCanvas.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        // Raíz anclada a la esquina elegida
        raiz = NuevoRect("BarraBoss", goCanvas.transform);
        raiz.anchorMin = raiz.anchorMax = anclaje;
        raiz.pivot = anclaje;
        raiz.sizeDelta = tamano + new Vector2(0f, 50f);
        raiz.anchoredPosition = posicion;
        posicionBase = posicion;
        grupo = raiz.gameObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        // Nombre del boss encima de la barra
        RectTransform rtNombre = NuevoRect("Nombre", raiz);
        rtNombre.anchorMin = new Vector2(0f, 1f);
        rtNombre.anchorMax = new Vector2(1f, 1f);
        rtNombre.pivot = new Vector2(0.5f, 1f);
        rtNombre.sizeDelta = new Vector2(0f, 46f);
        rtNombre.anchoredPosition = Vector2.zero;
        txtNombre = rtNombre.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null) txtNombre.font = fuente;
        txtNombre.text = nombreBoss;
        txtNombre.fontSize = 36;
        txtNombre.fontStyle = FontStyles.Bold;
        txtNombre.alignment = anclaje.x > 0.5f ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft;
        txtNombre.color = new Color(1f, 0.85f, 0.2f);
        txtNombre.outlineWidth = 0.2f;
        txtNombre.outlineColor = new Color32(40, 10, 0, 255);
        txtNombre.raycastTarget = false;

        // Marco blanco (como la barra de escudo de la nave)
        RectTransform marco = NuevoRect("Marco", raiz);
        marco.anchorMin = new Vector2(0f, 0f);
        marco.anchorMax = new Vector2(1f, 0f);
        marco.pivot = new Vector2(0.5f, 0f);
        marco.sizeDelta = new Vector2(0f, tamano.y + 8f);
        marco.anchoredPosition = Vector2.zero;
        Image imgMarco = marco.gameObject.AddComponent<Image>();
        imgMarco.color = colorMarco;
        imgMarco.raycastTarget = false;

        // Contenedor interior (es lo que tiembla)
        contenedorBarra = NuevoRect("Barra", marco);
        contenedorBarra.anchorMin = Vector2.zero;
        contenedorBarra.anchorMax = Vector2.one;
        contenedorBarra.offsetMin = new Vector2(4f, 4f);
        contenedorBarra.offsetMax = new Vector2(-4f, -4f);
        Image imgFondo = contenedorBarra.gameObject.AddComponent<Image>();
        imgFondo.color = colorFondo;
        imgFondo.raycastTarget = false;

        estela = NuevaFranja("Estela", colorEstela);
        relleno = NuevaFranja("Relleno", colorLleno);
        imgRelleno = relleno.GetComponent<Image>();

        // Brillo superior para darle volumen
        RectTransform brillo = NuevoRect("Brillo", relleno);
        brillo.anchorMin = new Vector2(0f, 0.55f);
        brillo.anchorMax = Vector2.one;
        brillo.offsetMin = brillo.offsetMax = Vector2.zero;
        Image imgBrillo = brillo.gameObject.AddComponent<Image>();
        imgBrillo.color = new Color(1f, 1f, 1f, 0.25f);
        imgBrillo.raycastTarget = false;

        raiz.gameObject.SetActive(false);
    }

    private RectTransform NuevaFranja(string nombre, Color color)
    {
        RectTransform rt = NuevoRect(nombre, contenedorBarra);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    private static RectTransform NuevoRect(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }
}
