using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Contador de enemigos derribados ("hits") y mensajes "HIT +N" (estilo Star Fox 64).
// - Cada enemigo derribado por el jugador suma 1 al contador.
// - Si un mismo ataque (disparo cargado, bomba, un láser que atraviesa...) derriba a 2 o más enemigos,
//   aparece "HIT +N" sobre el punto del impacto.
// - Al morir, el contador vuelve al valor que tenía en el último checkpoint (como en el original).
// Construye su propia interfaz: basta con ponerlo en un objeto vacío de la escena.
public class MarcadorHits : MonoBehaviour
{
    public static MarcadorHits Instancia { get; private set; }

    // ------------------------------------------------------------------ Estado de la partida (sobrevive a la recarga)
    public static int Hits { get; private set; }
    private static int hitsEnCheckpoint = 0;
    public static int AnillosOro { get; private set; }
    private static int anillosEnCheckpoint = 0;

    [Header("Aspecto")]
    public TMP_FontAsset fuente;                          // Vacío = fuente por defecto de TextMeshPro
    public Color colorContador = new Color(0.55f, 0.8f, 1f, 0.9f);
    public Color colorPopup = Color.white;

    [Header("Contador")]
    public bool mostrarContador = true;
    public Vector2 posicionContador = new Vector2(60f, -150f);   // Desde la esquina superior izquierda (en una pantalla de 1920x1080)
    public float tamanoContador = 90f;
    public int cifras = 3;                                // 3 = "007"
    public TMP_Text textoExterno;                         // Opcional: si la HUD ya tiene un texto para los hits, se escribe también ahí

    [Header("Mensajes HIT +N")]
    public int minimoParaMensaje = 2;                     // 1 = también sale "HIT +1" con cada derribo
    public float tamanoPopup = 64f;
    public float duracionPopup = 1.3f;
    public int bonusBoss = 10;                            // Hits extra al derrotar al boss (0 = ninguno)

    [Header("Anillos dorados (3 = vida extra)")]
    public bool mostrarAnillos = true;
    public int anillosParaVida = 3;
    public Vector2 desplazamientoAnillos = new Vector2(200f, -18f);  // A la derecha del contador
    public float tamanoAnillo = 54f;
    public Color colorAnilloVacio = new Color(0.55f, 0.65f, 0.8f, 0.35f);
    public Color colorAnilloLleno = new Color(1f, 0.82f, 0.2f, 1f);
    public string personajeVidaExtra = "Slippy";
    public string textoVidaExtra = "¡Tres anillos dorados! ¡Vida extra!";

    // ------------------------------------------------------------------ Agrupación de derribos por ataque
    private static int profundidadAtaque = 0;
    private static int derribosEnAtaque = 0;
    private static Vector3 puntoAtaque;

    private TextMeshProUGUI textoContador;
    private RectTransform raizCanvas;
    private Canvas canvas;
    private readonly List<TextMeshProUGUI> poolPopups = new List<TextMeshProUGUI>();
    private readonly List<Image> huecosAnillo = new List<Image>();
    private float pulsoContador = 0f;

    // ================================================================== API estática (la usan enemigos y proyectiles)

    // Lo llama ItemRecogible al coger un anillo dorado. Al llegar a 3: vida extra y los huecos se vacían.
    public static void SumarAnilloOro(Vector3 posicion)
    {
        int necesarios = Instancia != null ? Mathf.Max(1, Instancia.anillosParaVida) : 3;
        AnillosOro++;

        if (Instancia != null) Instancia.AnimarHueco(AnillosOro - 1);

        if (AnillosOro >= necesarios)
        {
            AnillosOro = 0;

            SistemaEscudoYVidas salud = FindFirstObjectByType<SistemaEscudoYVidas>();
            if (salud != null)
            {
                salud.vidasActuales++;
                EstadoPartida.vidas = salud.vidasActuales;
            }

            if (Instancia != null)
            {
                Instancia.MostrarTexto(posicion, "1UP");
                Instancia.StartCoroutine(Instancia.VaciarHuecos());
                SistemaDialogos.Decir(Instancia.personajeVidaExtra, Instancia.textoVidaExtra, 1f);
            }
            GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.recogidaVida : null);
        }
    }

    // Llamar antes de aplicar el daño de un ataque...
    public static void IniciarAtaque(Vector3 punto)
    {
        if (profundidadAtaque == 0)
        {
            derribosEnAtaque = 0;
            puntoAtaque = punto;
        }
        profundidadAtaque++;
    }

    // ...y justo después. Si el ataque ha derribado a varios enemigos, sale el mensaje.
    public static void FinAtaque()
    {
        profundidadAtaque = Mathf.Max(0, profundidadAtaque - 1);
        if (profundidadAtaque > 0) return;

        if (Instancia != null && derribosEnAtaque >= Instancia.minimoParaMensaje)
            Instancia.MostrarPopup(puntoAtaque, derribosEnAtaque);

        derribosEnAtaque = 0;
    }

    // Lo llaman los enemigos al ser derribados por el jugador
    public static void RegistrarDerribo(Vector3 posicion)
    {
        Hits++;
        if (profundidadAtaque > 0) derribosEnAtaque++;
        if (Instancia != null) Instancia.ActualizarContador(true);
    }

    // Hits extra sueltos (p. ej. al derrotar al boss)
    public static void Bonus(int cantidad, Vector3 posicion)
    {
        if (cantidad <= 0) return;
        Hits += cantidad;
        if (Instancia != null)
        {
            Instancia.ActualizarContador(true);
            Instancia.MostrarPopup(posicion, cantidad);
        }
    }

    // ================================================================== Ciclo de vida

    void Awake()
    {
        Instancia = this;
        profundidadAtaque = 0;
        derribosEnAtaque = 0;
        ConstruirUI();
    }

    void OnEnable()
    {
        CheckpointManager.OnCheckpoint += AlCruzarCheckpoint;
        BossFinal.OnBossDerrotado += AlDerrotarBoss;
    }

    void OnDisable()
    {
        CheckpointManager.OnCheckpoint -= AlCruzarCheckpoint;
        BossFinal.OnBossDerrotado -= AlDerrotarBoss;
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        // Partida nueva: a cero. Al reaparecer: el valor del último checkpoint.
        if (EstadoPartida.esReaparicion)
        {
            Hits = hitsEnCheckpoint;
            AnillosOro = anillosEnCheckpoint;
        }
        else
        {
            Hits = 0;
            hitsEnCheckpoint = 0;
            AnillosOro = 0;
            anillosEnCheckpoint = 0;
        }
        ActualizarContador(false);
        PintarHuecos();
    }

    void Update()
    {
        // Pequeño "latido" del contador al sumar
        if (pulsoContador > 0f && textoContador != null)
        {
            pulsoContador = Mathf.Max(0f, pulsoContador - Time.deltaTime * 4f);
            textoContador.rectTransform.localScale = Vector3.one * (1f + pulsoContador * 0.25f);
        }
    }

    private void AlCruzarCheckpoint(int indice)
    {
        hitsEnCheckpoint = Hits;
        anillosEnCheckpoint = AnillosOro;
    }

    private void AlDerrotarBoss()
    {
        BossFinal boss = FindFirstObjectByType<BossFinal>();
        Vector3 pos = boss != null ? boss.transform.position + Vector3.up * 15f : Vector3.zero;
        Bonus(bonusBoss, pos);
    }

    // ================================================================== Interfaz

    private void ActualizarContador(bool animar)
    {
        string texto = Hits.ToString().PadLeft(cifras, '0');
        if (textoContador != null) textoContador.text = texto;
        if (textoExterno != null) textoExterno.text = texto;
        if (animar) pulsoContador = 1f;
    }

    private void MostrarPopup(Vector3 posicionMundo, int cantidad)
    {
        TextMeshProUGUI t = ObtenerPopup();
        t.text = "HIT +" + cantidad;
        GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.bonusHit : null);
        StartCoroutine(AnimarPopup(t, posicionMundo));
    }

    private void MostrarTexto(Vector3 posicionMundo, string texto)
    {
        TextMeshProUGUI t = ObtenerPopup();
        t.text = texto;
        StartCoroutine(AnimarPopup(t, posicionMundo));
    }

    // ------------------------------------------------------------------ Huecos de anillos dorados

    private void PintarHuecos()
    {
        for (int i = 0; i < huecosAnillo.Count; i++)
        {
            huecosAnillo[i].color = i < AnillosOro ? colorAnilloLleno : colorAnilloVacio;
            huecosAnillo[i].rectTransform.localScale = Vector3.one;
        }
    }

    private void AnimarHueco(int indice)
    {
        if (indice < 0 || indice >= huecosAnillo.Count) return;
        StartCoroutine(PopHueco(huecosAnillo[indice]));
    }

    // El hueco se llena con un "pop" y un destello blanco
    private IEnumerator PopHueco(Image hueco)
    {
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            float k = t / 0.35f;
            hueco.rectTransform.localScale = Vector3.one * (k < 0.4f ? Mathf.Lerp(1f, 1.6f, k / 0.4f) : Mathf.Lerp(1.6f, 1f, (k - 0.4f) / 0.6f));
            hueco.color = Color.Lerp(Color.white, colorAnilloLleno, k);
            yield return null;
        }
        hueco.rectTransform.localScale = Vector3.one;
        hueco.color = colorAnilloLleno;
    }

    // Con los 3 llenos: parpadean juntos y se vacían
    private IEnumerator VaciarHuecos()
    {
        yield return new WaitForSeconds(0.35f);
        for (int n = 0; n < 6; n++)
        {
            foreach (Image h in huecosAnillo) h.color = n % 2 == 0 ? Color.white : colorAnilloLleno;
            yield return new WaitForSeconds(0.1f);
        }
        PintarHuecos();
    }

    // Aro con borde suave (para no depender de ningún sprite)
    private static Sprite CrearSpriteAnillo(int res)
    {
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        float r = res * 0.5f;
        float radioExt = r - 1f, radioInt = r * 0.55f;
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(radioExt - d) * Mathf.Clamp01(d - radioInt);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
    }

    private IEnumerator AnimarPopup(TextMeshProUGUI t, Vector3 posicionMundo)
    {
        RectTransform rt = t.rectTransform;
        t.gameObject.SetActive(true);

        Vector2 posPantalla = APantalla(posicionMundo);
        float tiempo = 0f;

        while (tiempo < duracionPopup)
        {
            tiempo += Time.deltaTime;
            float k = tiempo / duracionPopup;

            // Aparece con un "pop", sube despacio y se desvanece al final
            float escala = k < 0.12f ? Mathf.Lerp(0.2f, 1.35f, k / 0.12f)
                         : k < 0.25f ? Mathf.Lerp(1.35f, 1f, (k - 0.12f) / 0.13f)
                         : 1f;
            rt.localScale = Vector3.one * escala;
            rt.anchoredPosition = posPantalla + Vector2.up * (60f * k);

            Color c = colorPopup;
            c.a = k < 0.75f ? 1f : Mathf.Lerp(1f, 0f, (k - 0.75f) / 0.25f);
            // Parpadeo rápido al principio, como en el original
            if (k < 0.25f && Mathf.Repeat(tiempo, 0.08f) < 0.04f) c = new Color(1f, 0.9f, 0.3f, c.a);
            t.color = c;

            yield return null;
        }

        t.gameObject.SetActive(false);
    }

    // Convierte una posición del mundo a coordenadas del Canvas (si está detrás de la cámara, centro de pantalla)
    private Vector2 APantalla(Vector3 posicionMundo)
    {
        Camera cam = Camera.main;
        if (cam == null) return Vector2.zero;

        Vector3 sp = cam.WorldToScreenPoint(posicionMundo);
        if (sp.z < 0f) return Vector2.zero;

        // Que no se salga de la pantalla
        sp.x = Mathf.Clamp(sp.x, Screen.width * 0.12f, Screen.width * 0.88f);
        sp.y = Mathf.Clamp(sp.y, Screen.height * 0.2f, Screen.height * 0.85f);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(raizCanvas, sp, null, out Vector2 local);
        return local;
    }

    private TextMeshProUGUI ObtenerPopup()
    {
        foreach (TextMeshProUGUI p in poolPopups)
            if (!p.gameObject.activeSelf) return p;

        TextMeshProUGUI nuevo = CrearTexto("HitPopup", raizCanvas, tamanoPopup, TextAlignmentOptions.Center);
        RectTransform rt = nuevo.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(500f, 100f);
        nuevo.fontStyle = FontStyles.Bold;
        nuevo.outlineWidth = 0.25f;
        nuevo.outlineColor = new Color32(20, 20, 40, 255);
        nuevo.gameObject.SetActive(false);
        poolPopups.Add(nuevo);
        return nuevo;
    }

    private void ConstruirUI()
    {
        if (fuente == null) fuente = TMP_Settings.defaultFontAsset;

        GameObject goCanvas = new GameObject("UI_Hits", typeof(RectTransform));
        goCanvas.transform.SetParent(transform, false);
        canvas = goCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler cs = goCanvas.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        raizCanvas = (RectTransform)goCanvas.transform;

        if (mostrarContador)
        {
            textoContador = CrearTexto("ContadorHits", raizCanvas, tamanoContador, TextAlignmentOptions.TopLeft);
            RectTransform rt = textoContador.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(400f, 120f);
            rt.anchoredPosition = posicionContador;
            textoContador.color = colorContador;
            textoContador.fontStyle = FontStyles.Bold;
            textoContador.outlineWidth = 0.2f;
            textoContador.outlineColor = new Color32(10, 30, 60, 255);
        }

        // Huecos de anillos dorados a la derecha del contador (los círculos de Star Fox 64)
        if (mostrarAnillos)
        {
            Sprite aro = CrearSpriteAnillo(64);
            for (int i = 0; i < Mathf.Max(1, anillosParaVida); i++)
            {
                GameObject go = new GameObject("HuecoAnillo_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(raizCanvas, false);
                RectTransform rtAro = (RectTransform)go.transform;
                rtAro.anchorMin = rtAro.anchorMax = new Vector2(0f, 1f);
                rtAro.pivot = new Vector2(0.5f, 0.5f);
                rtAro.sizeDelta = new Vector2(tamanoAnillo, tamanoAnillo);
                rtAro.anchoredPosition = posicionContador + desplazamientoAnillos + new Vector2(i * (tamanoAnillo + 8f), -tamanoAnillo * 0.5f);

                Image img = go.GetComponent<Image>();
                img.sprite = aro;
                img.color = colorAnilloVacio;
                img.raycastTarget = false;
                huecosAnillo.Add(img);
            }
        }
    }

    private TextMeshProUGUI CrearTexto(string nombre, Transform padre, float tamano, TextAlignmentOptions alineacion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.fontSize = tamano;
        t.alignment = alineacion;
        t.raycastTarget = false;
        return t;
    }
}
