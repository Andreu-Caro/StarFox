using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pantalla de resultados al completar el nivel (estilo Star Fox 64).
// - "MISIÓN COMPLETADA", enemigos derribados contando de 0 hasta el total, porcentaje del nivel y récord.
// - Medalla si se llega al mínimo de hits (en Star Fox 64 eran 150 en Corneria; aquí se calcula según
//   los enemigos que hay en el nivel, o se puede fijar a mano).
// - Al terminar (clic / tecla o pasados unos segundos) da paso al panel de victoria.
// Construye su propia interfaz: va en el prefab Managers junto a los demás gestores.
public class PantallaResultados : MonoBehaviour
{
    public static PantallaResultados Instancia { get; private set; }

    [Header("Textos")]
    public string titulo = "MISIÓN COMPLETADA";
    public string nombreNivel = "CORNERIA";

    [Header("Medalla")]
    [Tooltip("Hits necesarios para la medalla. 0 = automático según el porcentaje de abajo")]
    public int hitsParaMedalla = 0;
    [Range(0.1f, 1f)] public float porcentajeMedalla = 0.8f;   // 80 % de los enemigos del nivel

    [Header("Aspecto")]
    public TMP_FontAsset fuente;                               // Vacío = fuente por defecto de TextMeshPro
    public Sprite imagenMedalla;                               // Opcional: si no hay, se dibuja una medalla con texto
    public Color colorPanel = new Color(0.05f, 0.08f, 0.25f, 0.85f);
    public Color colorTitulo = new Color(1f, 0.85f, 0.2f);

    [Header("Ritmo")]
    public float duracionConteo = 2.2f;
    public float tiempoMaximo = 9f;                            // Pasa sola al panel de victoria tras este tiempo

    [Header("Sonido (si se dejan vacíos usa los del GestorAudio)")]
    public AudioClip sonidoConteo;
    public AudioClip sonidoMedalla;

    private int enemigosEnNivel = 0;
    private CanvasGroup grupo;
    private RectTransform panel;
    private TextMeshProUGUI txtTitulo, txtHits, txtPorcentaje, txtRecord, txtMedallaInfo, txtContinuar;
    private RectTransform medalla;
    private bool mostrando = false;

    private const string ClaveRecord = "StarFox_RecordHits";

    void Awake()
    {
        Instancia = this;
        ConstruirUI();
    }

    void OnDisable()
    {
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        // Contamos todos los enemigos del nivel, también los de oleadas que aún están desactivadas
        enemigosEnNivel =
            FindObjectsByType<EnemigoA>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length +
            FindObjectsByType<EnemigoKamikaze>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length +
            FindObjectsByType<EnemigoTorreta>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
    }

    public int HitsNecesarios()
    {
        if (hitsParaMedalla > 0) return hitsParaMedalla;
        return Mathf.Max(1, Mathf.RoundToInt(enemigosEnNivel * porcentajeMedalla));
    }

    // Lo llama BossFinal al terminar la explosión. 'alTerminar' muestra el panel de victoria.
    public void Mostrar(System.Action alTerminar)
    {
        if (mostrando) return;
        mostrando = true;

        // Que el clic para continuar no dispare la nave
        LaserShoot laser = FindFirstObjectByType<LaserShoot>();
        if (laser != null) laser.enabled = false;

        StartCoroutine(RetenerPanelFinPartida());
        StartCoroutine(Secuencia(alTerminar));
    }

    // ================================================================== Secuencia

    private IEnumerator Secuencia(System.Action alTerminar)
    {
        int hits = MarcadorHits.Hits;
        int necesarios = HitsNecesarios();
        bool medallaConseguida = hits >= necesarios;

        int recordAnterior = PlayerPrefs.GetInt(ClaveRecord, 0);
        bool nuevoRecord = hits > recordAnterior;
        if (nuevoRecord)
        {
            PlayerPrefs.SetInt(ClaveRecord, hits);
            PlayerPrefs.Save();
        }

        // Estado inicial
        grupo.gameObject.SetActive(true);
        grupo.alpha = 0f;
        txtHits.text = "0";
        txtPorcentaje.text = "";
        txtRecord.text = "";
        txtMedallaInfo.text = "";
        txtContinuar.text = "";
        medalla.gameObject.SetActive(false);

        // 1. Aparece el panel y el título con un "pop"
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.5f);
            grupo.alpha = k;
            txtTitulo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, 1f - (1f - k) * (1f - k));
            yield return null;
        }
        yield return Esperar(0.4f);

        // 2. Cuenta de enemigos derribados
        AudioClip tic = sonidoConteo != null ? sonidoConteo : (GestorAudio.Instancia != null ? GestorAudio.Instancia.bonusHit : null);
        int mostrado = 0;
        t = 0f;
        float duracion = hits > 0 ? duracionConteo : 0.01f;
        while (mostrado < hits)
        {
            t += Time.unscaledDeltaTime;
            int nuevo = Mathf.Min(hits, Mathf.CeilToInt(hits * Mathf.Clamp01(t / duracion)));
            if (nuevo != mostrado)
            {
                mostrado = nuevo;
                txtHits.text = mostrado.ToString();
                txtHits.rectTransform.localScale = Vector3.one * 1.12f;
                GestorAudio.Sonar(tic, null, 0.5f, 0f);
            }
            txtHits.rectTransform.localScale = Vector3.Lerp(txtHits.rectTransform.localScale, Vector3.one, 0.3f);
            yield return null;
        }
        txtHits.text = hits.ToString();
        txtHits.rectTransform.localScale = Vector3.one;

        if (enemigosEnNivel > 0)
        {
            int porcentaje = Mathf.Min(100, Mathf.RoundToInt(100f * hits / enemigosEnNivel));
            txtPorcentaje.text = $"{porcentaje}% de los enemigos del nivel";
        }
        yield return Esperar(0.5f);

        // 3. Medalla
        if (medallaConseguida)
        {
            medalla.gameObject.SetActive(true);
            txtMedallaInfo.text = "¡MEDALLA CONSEGUIDA!";
            txtMedallaInfo.color = colorTitulo;

            AudioClip sm = sonidoMedalla != null ? sonidoMedalla : (GestorAudio.Instancia != null ? GestorAudio.Instancia.recogidaVida : null);
            GestorAudio.Sonar(sm);
            EfectosVisuales.Sacudir(0.2f);

            t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.45f);
                float escala = k < 0.6f ? Mathf.Lerp(0f, 1.3f, k / 0.6f) : Mathf.Lerp(1.3f, 1f, (k - 0.6f) / 0.4f);
                medalla.localScale = Vector3.one * escala;
                medalla.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, 0f, k));
                yield return null;
            }
        }
        else
        {
            txtMedallaInfo.text = $"Medalla: {necesarios} hits (te faltaron {necesarios - hits})";
            txtMedallaInfo.color = new Color(0.75f, 0.8f, 0.95f);
        }
        yield return Esperar(0.4f);

        // 4. Récord
        txtRecord.text = nuevoRecord ? "¡NUEVO RÉCORD!" : $"Récord: {recordAnterior}";
        txtRecord.color = nuevoRecord ? colorTitulo : Color.white;

        // 5. Esperar a que el jugador continúe (o pasar solo)
        float espera = 0f;
        float minimo = 0.6f;
        while (espera < tiempoMaximo)
        {
            espera += Time.unscaledDeltaTime;

            // Brillo de la medalla y texto parpadeante
            if (medalla.gameObject.activeSelf)
                medalla.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.04f);
            txtContinuar.text = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f ? "Pulsa cualquier tecla para continuar" : "";

            if (espera > minimo && AlgoPulsado()) break;
            yield return null;
        }

        // 6. Desvanecer y pasar al panel de victoria
        t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            grupo.alpha = 1f - Mathf.Clamp01(t / 0.35f);
            yield return null;
        }
        grupo.gameObject.SetActive(false);
        mostrando = false;
        yield return null;   // Deja que RetenerPanelFinPartida termine antes de abrir el panel de victoria

        alTerminar?.Invoke();
    }

    // Si algún otro script abre el panel de fin de partida mientras salen los resultados, lo escondemos:
    // el panel de victoria / reiniciar siempre debe salir después de esta pantalla.
    private IEnumerator RetenerPanelFinPartida()
    {
        GameFlowController flow = FindFirstObjectByType<GameFlowController>();
        if (flow == null || flow.panelFinPartida == null) yield break;

        while (mostrando)
        {
            if (flow.panelFinPartida.activeSelf) flow.panelFinPartida.SetActive(false);
            yield return null;
        }
    }

    private static bool AlgoPulsado()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) return true;
        return false;
    }

    private static IEnumerator Esperar(float segundos)
    {
        float t = 0f;
        while (t < segundos) { t += Time.unscaledDeltaTime; yield return null; }
    }

    // ================================================================== Interfaz

    private void ConstruirUI()
    {
        if (fuente == null) fuente = TMP_Settings.defaultFontAsset;

        GameObject goCanvas = new GameObject("UI_Resultados", typeof(RectTransform));
        goCanvas.transform.SetParent(transform, false);
        Canvas canvas = goCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;   // Por encima de la HUD, los diálogos y el marcador
        CanvasScaler cs = goCanvas.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        grupo = goCanvas.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        panel = NuevoRect("Panel", goCanvas.transform, new Vector2(1100f, 760f), Vector2.zero);
        Image fondo = panel.gameObject.AddComponent<Image>();
        fondo.color = colorPanel;
        fondo.raycastTarget = false;

        txtTitulo = NuevoTexto("Titulo", panel, titulo, 80, colorTitulo, new Vector2(0f, 295f), new Vector2(1040f, 100f), true);
        // Siempre en una sola línea: si no cabe, la letra se reduce (sin llegar a partirse en dos líneas)
        txtTitulo.enableAutoSizing = true;
        txtTitulo.fontSizeMax = 80f;
        txtTitulo.fontSizeMin = 55f;
        NuevoTexto("Nivel", panel, nombreNivel, 52, new Color(0.85f, 0.9f, 1f), new Vector2(0f, 210f), new Vector2(1060f, 70f), false);

        NuevoTexto("EtiquetaHits", panel, "ENEMIGOS DERRIBADOS", 46, Color.white, new Vector2(-150f, 85f), new Vector2(700f, 70f), true);
        txtHits = NuevoTexto("Hits", panel, "0", 120, new Color(0.55f, 0.8f, 1f), new Vector2(-150f, -15f), new Vector2(500f, 140f), true);
        txtPorcentaje = NuevoTexto("Porcentaje", panel, "", 34, new Color(0.8f, 0.85f, 1f), new Vector2(-150f, -105f), new Vector2(700f, 50f), false);

        // Medalla: imagen propia o un círculo dorado con texto
        medalla = NuevoRect("Medalla", panel, new Vector2(230f, 230f), new Vector2(320f, 20f));
        Image imgMedalla = medalla.gameObject.AddComponent<Image>();
        imgMedalla.raycastTarget = false;
        if (imagenMedalla != null)
        {
            imgMedalla.sprite = imagenMedalla;
            imgMedalla.preserveAspect = true;
        }
        else
        {
            // Medalla dorada de dos tonos con el número de la misión
            imgMedalla.sprite = CrearCirculo(128);
            imgMedalla.color = new Color(1f, 0.78f, 0.15f);
            RectTransform centro = NuevoRect("Centro", medalla, new Vector2(150f, 150f), Vector2.zero);
            Image imgCentro = centro.gameObject.AddComponent<Image>();
            imgCentro.sprite = imgMedalla.sprite;
            imgCentro.color = new Color(1f, 0.92f, 0.45f);
            imgCentro.raycastTarget = false;
            NuevoTexto("TextoMedalla", centro, "1", 110, new Color(0.75f, 0.45f, 0.05f), Vector2.zero, new Vector2(150f, 150f), true);
        }

        txtMedallaInfo = NuevoTexto("InfoMedalla", panel, "", 44, colorTitulo, new Vector2(0f, -200f), new Vector2(1060f, 60f), true);
        txtRecord = NuevoTexto("Record", panel, "", 38, Color.white, new Vector2(0f, -265f), new Vector2(1060f, 55f), false);
        txtContinuar = NuevoTexto("Continuar", panel, "", 30, new Color(0.8f, 0.85f, 1f), new Vector2(0f, -340f), new Vector2(1060f, 45f), false);

        goCanvas.SetActive(false);
    }

    private RectTransform NuevoRect(string nombre, Transform padre, Vector2 tamano, Vector2 posicion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = tamano;
        rt.anchoredPosition = posicion;
        return rt;
    }

    private TextMeshProUGUI NuevoTexto(string nombre, Transform padre, string texto, float tamano, Color color, Vector2 posicion, Vector2 caja, bool negrita)
    {
        RectTransform rt = NuevoRect(nombre, padre, caja, posicion);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.text = texto;
        t.fontSize = tamano;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        if (negrita) t.fontStyle = FontStyles.Bold;
        t.outlineWidth = 0.18f;
        t.outlineColor = new Color32(5, 10, 40, 255);
        return t;
    }

    // Círculo con borde suave, para la medalla por defecto
    private Sprite CrearCirculo(int res)
    {
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        float r = res * 0.5f;
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(r - d);                                     // borde suave
                float brillo = d < r * 0.82f ? 1f : 0.75f;                          // aro exterior más oscuro
                tex.SetPixel(x, y, new Color(brillo, brillo, brillo, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
    }
}
