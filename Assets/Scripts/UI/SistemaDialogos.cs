using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Panel de misión al empezar el nivel + diálogos de la escuadrilla durante la partida (estilo Star Fox 64).
// Construye toda su interfaz por código: basta con ponerlo en un objeto vacío de la escena.
//
// - Panel de misión: al empezar (título, planeta, vidas y escuadrilla). Al reaparecer solo muestra las vidas.
// - Guion: líneas que salen al llegar a cierta Z del nivel (avisos de enemigos, ayudas de controles...).
// - Eventos automáticos: escudo bajo, checkpoints, boss, ítems y victoria.
// - Desde cualquier script:  SistemaDialogos.Decir("Peppy", "¡Cuidado!");
public class SistemaDialogos : MonoBehaviour
{
    [System.Serializable]
    public class Personaje
    {
        public string nombre = "Peppy";
        public Sprite retrato;                       // Si no hay retrato se muestra la inicial
        public Color colorMarco = Color.red;
        [Range(0.5f, 2f)] public float tonoVoz = 1f;
        public bool enEscuadrilla = true;            // Sale en el panel de misión

        public Personaje() { }
        public Personaje(string n, Color c, float tono, bool escuadrilla)
        {
            nombre = n; colorMarco = c; tonoVoz = tono; enEscuadrilla = escuadrilla;
        }
    }

    [System.Serializable]
    public class Linea
    {
        public string personaje = "Peppy";
        [TextArea(1, 3)] public string texto = "";
        public float pausaExtra = 1.4f;              // Segundos que se queda el texto completo en pantalla

        public Linea() { }
        public Linea(string p, string t, float pausa = 1.4f) { personaje = p; texto = t; pausaExtra = pausa; }
    }

    [System.Serializable]
    public class EntradaGuion
    {
        public string nota = "";                     // Solo para orientarse en el Inspector
        public float z = 0f;                         // Se dispara cuando la nave pasa esta Z
        public Linea[] lineas = new Linea[0];

        public EntradaGuion() { }
        public EntradaGuion(string n, float zz, params Linea[] l) { nota = n; z = zz; lineas = l; }
    }

    public static SistemaDialogos Instancia { get; private set; }

    // ================================================================== Inspector

    [Header("Aspecto")]
    public TMP_FontAsset fuente;                     // Vacío = fuente por defecto de TextMeshPro
    public Sprite iconoVidas;                        // Opcional: icono de la nave para "x 3"
    public Color colorPanel = new Color(0.1f, 0.14f, 0.4f, 0.85f);
    public Color colorNombre = new Color(1f, 0.85f, 0.15f);
    public float velocidadTexto = 40f;               // Letras por segundo
    [Range(0f, 1f)] public float volumenVoz = 0.35f;
    [Tooltip("Tiempo mínimo que se queda cada mensaje en pantalla una vez escrito, aunque haya otros esperando.")]
    public float tiempoMinimoLectura = 2.5f;
    [Tooltip("Segundos extra de lectura por cada letra: los mensajes largos se quedan más rato.")]
    public float lecturaPorLetra = 0.04f;

    [Header("Panel de misión")]
    public string tituloMision = "MISIÓN Nº 1";
    public string planeta = "CORNERIA";
    public string subtitulo = "Antigua base militar";
    public float duracionPanel = 4f;

    [Header("Personajes")]
    public Personaje[] personajes =
    {
        new Personaje("Peppy",  new Color(0.9f, 0.15f, 0.15f), 0.85f, true),
        new Personaje("Slippy", new Color(0.2f, 0.85f, 0.25f), 1.35f, true),
        new Personaje("Falco",  new Color(0.2f, 0.6f, 1f),     1.0f,  true),
        new Personaje("ROB",    new Color(0.7f, 0.7f, 0.75f),  0.6f,  false),
    };

    [Header("Guion por posición (Z) en el nivel")]
    [Tooltip("Metros de antelación: cada mensaje sale cuando a la nave le faltan estos metros para llegar a su Z. Súbelo si los avisos llegan tarde.")]
    public float adelantoGuion = 80f;
    [Tooltip("Si está activo, los avisos del guion pasan por delante de los mensajes que estén esperando en la cola.")]
    public bool guionTienePrioridad = true;
    public EntradaGuion[] guion =
    {
        new EntradaGuion("Ayuda: disparo", 60f,
            new Linea("ROB", "Clic izquierdo: disparar. Mantenlo pulsado y suéltalo para un disparo cargado.")),
        new EntradaGuion("Ayuda: mira", 140f,
            new Linea("Peppy", "Apunta con el ratón, Fox. La mira te indica hacia dónde van los disparos.")),
        new EntradaGuion("Antes de la oleada 2", 270f,
            new Linea("Falco", "¡Cazas enemigos de frente! Por fin un poco de acción.")),
        new EntradaGuion("Torretas en los edificios", 470f,
            new Linea("Slippy", "¡Hay torretas en los tejados! Disparan ráfagas, no te quedes quieto.")),
        new EntradaGuion("Ayuda: suministros", 620f,
            new Linea("ROB", "Algunos enemigos sueltan suministros al ser destruidos. Recógelos.")),
        new EntradaGuion("Ayuda: tonel", 800f,
            new Linea("Peppy", "¡Si te llueven disparos, haz un tonel! Pulsa ESPACIO dos veces seguidas.")),
        new EntradaGuion("Ayuda: bombas", 1150f,
            new Linea("ROB", "Clic derecho: bomba. Daña a todo lo cercano y borra los disparos enemigos.")),
        new EntradaGuion("Oleada 5: Slippy en apuros", 1320f,
            new Linea("Slippy", "¡Tengo uno pegado a la cola! ¡Fox, ayúdame!"),
            new Linea("Falco", "Siempre igual, Slippy...")),
        new EntradaGuion("Oleada 6", 1780f,
            new Linea("Peppy", "¡Esas naves van directas a por ti! Derríbalas antes de que choquen.")),
        new EntradaGuion("Oleada 7", 2390f,
            new Linea("Falco", "Cada vez son más. Esto se está poniendo interesante.")),
        new EntradaGuion("Antes del boss", 2740f,
            new Linea("ROB", "Alerta: señal de gran tamaño detectada más adelante."),
            new Linea("Slippy", "Eso no suena nada bien...")),
    };

    [Header("Mensajes por eventos")]
    public Linea[] alEmpezar =
    {
        new Linea("Peppy", "Corneria está siendo atacada. Despejemos la zona, Fox."),
        new Linea("Falco", "Ya era hora. Intenta no quedarte atrás."),
        new Linea("Slippy", "¡Esperadme, que voy!"),
    };
    public Linea[] alReaparecer = { new Linea("Peppy", "¡Ánimo, Fox! Vuelve a intentarlo.") };
    public Linea[] escudoBajo = { new Linea("Peppy", "¡Tu escudo está muy bajo! Busca un anillo de suministro.") };
    public Linea[] checkpoint1 = { new Linea("Peppy", "Buen trabajo. Seguimos adelante.") };
    public Linea[] checkpoint2 = { new Linea("Slippy", "¡Ya queda poco para la base!") };
    public Linea[] bossAparece =
    {
        new Linea("Slippy", "¡Es una máquina gigante! Sus brazos protegen el núcleo."),
        new Linea("Peppy", "Destruye primero los brazos, Fox."),
    };
    public Linea[] bossPrimerBrazo = { new Linea("Falco", "¡Le has arrancado un brazo! No está mal.") };
    public Linea[] bossSinBrazos = { new Linea("Peppy", "¡El núcleo está al descubierto! ¡Ahora!") };
    public Linea[] bossFase2 = { new Linea("Slippy", "¡Se está poniendo furioso!") };
    public Linea[] bossFase3 = { new Linea("Peppy", "¡Aguanta, ya casi lo tienes!") };
    public Linea[] bossDerrotado =
    {
        new Linea("Falco", "Bueno... reconozco que no ha estado mal."),
        new Linea("Peppy", "Corneria está a salvo. ¡Volvamos a la base!"),
    };
    public Linea[] itemSupplyRing = { new Linea("ROB", "Escudo restaurado.", 0.8f) };
    public Linea[] itemLaser = { new Linea("ROB", "Láser mejorado.", 0.8f) };
    public Linea[] itemBomba = { new Linea("ROB", "Bomba añadida.", 0.8f) };
    public Linea[] itemVidaExtra = { new Linea("Slippy", "¡Una vida extra! ¡Genial!", 0.8f) };
    public Linea[] itemAnilloOro = { new Linea("ROB", "Anillo dorado. Reúne tres para conseguir una vida extra.", 1f) };

    // ================================================================== Estado interno

    private Transform jugador;
    private SistemaEscudoYVidas salud;
    private int indiceGuion = 0;
    private bool panelActivo = false;
    private bool avisoEscudoDado = false;
    private int brazosRotos = 0;
    private static readonly HashSet<TipoItem> itemsYaExplicados = new HashSet<TipoItem>();

    private readonly List<Linea> cola = new List<Linea>();
    private Coroutine rutinaCola;

    // UI
    private Canvas canvas;
    private RectTransform cajaDialogo;
    private Image marcoRetrato, imagenRetrato;
    private TextMeshProUGUI textoInicial, textoNombre, textoDialogo;
    private CanvasGroup grupoPanel;
    private RectTransform bloqueMision;
    private TextMeshProUGUI textoVidasPanel;

    private AudioSource audioVoz;
    private AudioClip clipVoz;

    // ================================================================== API pública

    public static void Decir(string personaje, string texto, float pausa = 1.4f)
    {
        if (Instancia != null) Instancia.Encolar(new[] { new Linea(personaje, texto, pausa) }, false);
    }

    public void Encolar(Linea[] lineas, bool urgente)
    {
        if (lineas == null || lineas.Length == 0) return;

        if (urgente) cola.InsertRange(0, lineas);
        else cola.AddRange(lineas);

        if (rutinaCola == null) rutinaCola = StartCoroutine(ProcesarCola());
    }

    // ================================================================== Ciclo de vida

    void Awake()
    {
        Instancia = this;

        // El guion se recorre en orden de Z: lo ordenamos por si se han añadido entradas al final de la lista
        if (guion != null) guion = guion.Where(e => e != null).OrderBy(e => e.z).ToArray();
        ConstruirUI();

        audioVoz = gameObject.AddComponent<AudioSource>();
        audioVoz.playOnAwake = false;
        audioVoz.spatialBlend = 0f;
        clipVoz = CrearClipVoz();
    }

    void OnEnable()
    {
        ItemRecogible.OnItemRecogido += AlRecogerItem;
        BossFinal.OnBossActivado += AlActivarseBoss;
        BossFinal.OnBossDerrotado += AlDerrotarBoss;
        BossFinal.OnFaseCambiada += AlCambiarFaseBoss;
        BossFinal.OnParteDestruida += AlRomperParteBoss;
        CheckpointManager.OnCheckpoint += AlCruzarCheckpoint;
    }

    void OnDisable()
    {
        ItemRecogible.OnItemRecogido -= AlRecogerItem;
        BossFinal.OnBossActivado -= AlActivarseBoss;
        BossFinal.OnBossDerrotado -= AlDerrotarBoss;
        BossFinal.OnFaseCambiada -= AlCambiarFaseBoss;
        BossFinal.OnParteDestruida -= AlRomperParteBoss;
        CheckpointManager.OnCheckpoint -= AlCruzarCheckpoint;
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        salud = FindFirstObjectByType<SistemaEscudoYVidas>();
        if (salud != null) jugador = salud.transform;

        // Saltamos las entradas del guion que ya quedan por detrás (al reaparecer en un checkpoint)
        if (jugador != null)
            while (indiceGuion < guion.Length && guion[indiceGuion].z <= jugador.position.z + adelantoGuion)
                indiceGuion++;

        StartCoroutine(PanelInicial(EstadoPartida.esReaparicion));
    }

    void Update()
    {
        if (jugador == null) return;

        // Guion por posición
        while (indiceGuion < guion.Length && jugador.position.z + adelantoGuion >= guion[indiceGuion].z)
        {
            Encolar(guion[indiceGuion].lineas, guionTienePrioridad);
            indiceGuion++;
        }

        // Aviso de escudo bajo (una vez cada vez que baja del 30 %)
        if (salud != null && salud.escudoMaximo > 0f && !salud.EstaDestruida)
        {
            float ratio = salud.escudoActual / salud.escudoMaximo;
            if (!avisoEscudoDado && ratio > 0f && ratio < 0.3f)
            {
                avisoEscudoDado = true;
                Encolar(escudoBajo, true);
            }
            else if (ratio > 0.5f)
            {
                avisoEscudoDado = false;
            }
        }
    }

    // ================================================================== Eventos

    private void AlRecogerItem(TipoItem tipo)
    {
        if (!itemsYaExplicados.Add(tipo)) return;   // Solo la primera vez de cada tipo
        switch (tipo)
        {
            case TipoItem.SupplyRing: Encolar(itemSupplyRing, false); break;
            case TipoItem.LaserUpgrade: Encolar(itemLaser, false); break;
            case TipoItem.Bomba: Encolar(itemBomba, false); break;
            case TipoItem.AnilloOro: Encolar(itemAnilloOro, false); break;
            default: Encolar(itemVidaExtra, false); break;
        }
    }

    private void AlCruzarCheckpoint(int indice)
    {
        Encolar(indice == 1 ? checkpoint1 : checkpoint2, false);
    }

    private void AlActivarseBoss() { cola.Clear(); Encolar(bossAparece, true); }
    private void AlCambiarFaseBoss(int fase) { Encolar(fase == 2 ? bossFase2 : bossFase3, false); }
    private void AlDerrotarBoss() { cola.Clear(); Encolar(bossDerrotado, true); }

    private void AlRomperParteBoss()
    {
        brazosRotos++;
        Encolar(brazosRotos == 1 ? bossPrimerBrazo : bossSinBrazos, false);
    }

    // ================================================================== Panel de misión

    private IEnumerator PanelInicial(bool reaparicion)
    {
        panelActivo = true;
        yield return null;   // Esperamos a que SistemaEscudoYVidas haya leído las vidas

        int vidas = salud != null ? salud.vidasActuales : 3;
        if (vidas <= 0 && EstadoPartida.vidas > 0) vidas = EstadoPartida.vidas;
        textoVidasPanel.text = "x " + vidas;
        bloqueMision.gameObject.SetActive(!reaparicion);

        grupoPanel.gameObject.SetActive(true);
        float total = reaparicion ? 2f : duracionPanel;

        // Aparece con un pequeño "zoom" y se desvanece al final
        float t = 0f;
        while (t < total)
        {
            t += Time.deltaTime;
            float entrada = Mathf.Clamp01(t / 0.4f);
            float salida = Mathf.Clamp01((total - t) / 0.5f);
            grupoPanel.alpha = Mathf.Min(entrada, salida);
            bloqueMision.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, EaseOut(entrada));
            yield return null;
        }

        grupoPanel.gameObject.SetActive(false);
        panelActivo = false;

        Encolar(reaparicion ? alReaparecer : alEmpezar, true);
    }

    // ================================================================== Cola de diálogos

    private IEnumerator ProcesarCola()
    {
        while (panelActivo) yield return null;

        yield return AnimarCaja(true);

        while (cola.Count > 0)
        {
            Linea linea = cola[0];
            cola.RemoveAt(0);
            yield return MostrarLinea(linea);
        }

        yield return AnimarCaja(false);
        rutinaCola = null;

        // Si llegó algo mientras se escondía la caja, volvemos a empezar
        if (cola.Count > 0) rutinaCola = StartCoroutine(ProcesarCola());
    }

    private IEnumerator MostrarLinea(Linea linea)
    {
        Personaje p = BuscarPersonaje(linea.personaje);

        textoNombre.text = linea.personaje.ToUpper();
        marcoRetrato.color = p != null ? p.colorMarco : Color.gray;
        if (p != null && p.retrato != null)
        {
            imagenRetrato.sprite = p.retrato;
            imagenRetrato.color = Color.white;
            textoInicial.text = "";
        }
        else
        {
            imagenRetrato.sprite = null;
            imagenRetrato.color = Color.Lerp(p != null ? p.colorMarco : Color.gray, Color.black, 0.55f);
            textoInicial.text = string.IsNullOrEmpty(linea.personaje) ? "?" : linea.personaje.Substring(0, 1).ToUpper();
        }

        // Efecto máquina de escribir con "voz" y retrato que se mueve al hablar
        textoDialogo.text = linea.texto;
        textoDialogo.maxVisibleCharacters = 0;
        textoDialogo.ForceMeshUpdate();
        int total = textoDialogo.textInfo.characterCount;

        float visibles = 0f;
        int ultimoSonido = 0;
        while (visibles < total)
        {
            visibles += velocidadTexto * Time.deltaTime;
            int n = Mathf.Min(total, Mathf.FloorToInt(visibles));
            textoDialogo.maxVisibleCharacters = n;

            if (n - ultimoSonido >= 2 && n > 0 && n <= linea.texto.Length && !char.IsWhiteSpace(linea.texto[n - 1]))
            {
                ultimoSonido = n;
                audioVoz.pitch = (p != null ? p.tonoVoz : 1f) * Random.Range(0.9f, 1.15f);
                audioVoz.PlayOneShot(clipVoz, volumenVoz);
            }

            marcoRetrato.rectTransform.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.04f);
            yield return null;
        }
        textoDialogo.maxVisibleCharacters = total;
        marcoRetrato.rectTransform.localScale = Vector3.one;

        // Tiempo de lectura: nunca menos del mínimo, y más cuanto más largo es el texto
        float lectura = Mathf.Max(linea.pausaExtra, tiempoMinimoLectura, total * lecturaPorLetra);
        yield return new WaitForSeconds(lectura);
    }

    private IEnumerator AnimarCaja(bool mostrar)
    {
        Vector2 dentro = new Vector2(70f, 45f);
        Vector2 fuera = new Vector2(70f, -300f);
        cajaDialogo.gameObject.SetActive(true);

        float dur = mostrar ? 0.3f : 0.2f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            cajaDialogo.anchoredPosition = mostrar
                ? Vector2.LerpUnclamped(fuera, dentro, EaseOutBack(k))
                : Vector2.Lerp(dentro, fuera, k * k);
            yield return null;
        }

        cajaDialogo.anchoredPosition = mostrar ? dentro : fuera;
        if (!mostrar) cajaDialogo.gameObject.SetActive(false);
    }

    private Personaje BuscarPersonaje(string nombre)
    {
        foreach (Personaje p in personajes)
            if (p != null && string.Equals(p.nombre, nombre, System.StringComparison.OrdinalIgnoreCase)) return p;
        return null;
    }

    // ================================================================== Construcción de la UI

    private void ConstruirUI()
    {
        if (fuente == null) fuente = TMP_Settings.defaultFontAsset;

        GameObject goCanvas = new GameObject("UI_Dialogos");
        goCanvas.transform.SetParent(transform, false);
        canvas = goCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler cs = goCanvas.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        ConstruirCajaDialogo(goCanvas.transform);
        ConstruirPanelMision(goCanvas.transform);
    }

    private void ConstruirCajaDialogo(Transform padre)
    {
        cajaDialogo = NuevoRect("CajaDialogo", padre, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1180f, 260f));
        cajaDialogo.anchoredPosition = new Vector2(70f, -300f);

        // Retrato con marco de color
        marcoRetrato = NuevaImagen("Marco", cajaDialogo, Color.red);
        Colocar(marcoRetrato.rectTransform, new Vector2(0f, 0f), new Vector2(110f, 110f), new Vector2(210f, 210f));
        imagenRetrato = NuevaImagen("Retrato", marcoRetrato.rectTransform, Color.black);
        Colocar(imagenRetrato.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 190f));
        imagenRetrato.preserveAspect = true;
        textoInicial = NuevoTexto("Inicial", imagenRetrato.rectTransform, "", 120, TextAlignmentOptions.Center, Color.white);
        Estirar(textoInicial.rectTransform);
        textoInicial.fontStyle = FontStyles.Bold;

        // Nombre del personaje en amarillo
        textoNombre = NuevoTexto("Nombre", cajaDialogo, "PEPPY", 44, TextAlignmentOptions.BottomLeft, colorNombre);
        Colocar(textoNombre.rectTransform, new Vector2(0f, 0f), new Vector2(560f, 215f), new Vector2(660f, 60f));
        textoNombre.fontStyle = FontStyles.Bold;
        textoNombre.outlineWidth = 0.2f;
        textoNombre.outlineColor = new Color32(40, 20, 0, 255);

        // Caja de texto azul
        Image panel = NuevaImagen("PanelTexto", cajaDialogo, colorPanel);
        Colocar(panel.rectTransform, new Vector2(0f, 0f), new Vector2(705f, 90f), new Vector2(950f, 180f));
        textoDialogo = NuevoTexto("Texto", panel.rectTransform, "", 40, TextAlignmentOptions.TopLeft, Color.white);
        Estirar(textoDialogo.rectTransform, 26f, 18f);

        cajaDialogo.gameObject.SetActive(false);
    }

    private void ConstruirPanelMision(Transform padre)
    {
        RectTransform raiz = NuevoRect("PanelMision", padre, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);
        grupoPanel = raiz.gameObject.AddComponent<CanvasGroup>();
        grupoPanel.blocksRaycasts = false;
        grupoPanel.interactable = false;

        // Bloque principal: misión, planeta y subtítulo
        bloqueMision = NuevoRect("BloqueMision", raiz, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1100f, 330f));
        bloqueMision.anchoredPosition = new Vector2(0f, 200f);
        Image fondo = bloqueMision.gameObject.AddComponent<Image>();
        fondo.color = new Color(0f, 0f, 0.05f, 0.45f);

        TextMeshProUGUI titulo = NuevoTexto("Titulo", bloqueMision, tituloMision, 96, TextAlignmentOptions.Center, Color.white);
        Colocar(titulo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 95f), new Vector2(1080f, 120f));
        titulo.fontStyle = FontStyles.Bold;
        TextMeshProUGUI txtPlaneta = NuevoTexto("Planeta", bloqueMision, planeta, 76, TextAlignmentOptions.Center, Color.white);
        Colocar(txtPlaneta.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1080f, 90f));
        TextMeshProUGUI txtSub = NuevoTexto("Subtitulo", bloqueMision, subtitulo, 50, TextAlignmentOptions.Center, new Color(0.85f, 0.9f, 1f));
        Colocar(txtSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -85f), new Vector2(1080f, 70f));
        foreach (TextMeshProUGUI t in new[] { titulo, txtPlaneta, txtSub })
        {
            t.outlineWidth = 0.15f;
            t.outlineColor = new Color32(0, 0, 30, 255);
        }

        // Escuadrilla (dentro del bloque principal, para que no salga al reaparecer)
        List<Personaje> equipo = new List<Personaje>();
        foreach (Personaje miembro in personajes) if (miembro != null && miembro.enEscuadrilla) equipo.Add(miembro);
        float ancho = 300f;
        for (int i = 0; i < equipo.Count; i++)
        {
            Personaje p = equipo[i];
            float x = (i - (equipo.Count - 1) * 0.5f) * ancho;

            Image marco = NuevaImagen("Marco_" + p.nombre, bloqueMision, p.colorMarco);
            Colocar(marco.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, -540f), new Vector2(190f, 190f));
            Image ret = NuevaImagen("Retrato", marco.rectTransform, p.retrato != null ? Color.white : Color.Lerp(p.colorMarco, Color.black, 0.55f));
            Colocar(ret.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(172f, 172f));
            ret.sprite = p.retrato;
            ret.preserveAspect = true;
            if (p.retrato == null)
            {
                TextMeshProUGUI ini = NuevoTexto("Inicial", ret.rectTransform, p.nombre.Substring(0, 1).ToUpper(), 110, TextAlignmentOptions.Center, Color.white);
                Estirar(ini.rectTransform);
            }

            TextMeshProUGUI nombre = NuevoTexto("Nombre", bloqueMision, p.nombre, 48, TextAlignmentOptions.Center, Color.white);
            Colocar(nombre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, -675f), new Vector2(280f, 60f));
            nombre.fontStyle = FontStyles.Bold;
            nombre.outlineWidth = 0.2f;
            nombre.outlineColor = new Color32(0, 0, 30, 255);
        }

        // Vidas (sale siempre, también al reaparecer)
        RectTransform bloqueVidas = NuevoRect("BloqueVidas", raiz, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(360f, 110f));
        bloqueVidas.anchoredPosition = new Vector2(0f, -40f);
        Image fondoVidas = bloqueVidas.gameObject.AddComponent<Image>();
        fondoVidas.color = new Color(0f, 0f, 0.05f, 0.45f);
        if (iconoVidas != null)
        {
            Image icono = NuevaImagen("Icono", bloqueVidas, Color.white);
            icono.sprite = iconoVidas;
            icono.preserveAspect = true;
            Colocar(icono.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-95f, 0f), new Vector2(90f, 90f));
        }
        textoVidasPanel = NuevoTexto("Vidas", bloqueVidas, "x 3", 80, TextAlignmentOptions.Center, Color.white);
        Colocar(textoVidasPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(iconoVidas != null ? 45f : 0f, 0f), new Vector2(220f, 100f));
        textoVidasPanel.fontStyle = FontStyles.Bold;

        raiz.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ Ayudantes de UI

    private RectTransform NuevoRect(string nombre, Transform padre, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 tamano)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.sizeDelta = tamano;
        return rt;
    }

    private Image NuevaImagen(string nombre, Transform padre, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private TextMeshProUGUI NuevoTexto(string nombre, Transform padre, string texto, float tamano, TextAlignmentOptions alineacion, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.text = texto;
        t.fontSize = tamano;
        t.alignment = alineacion;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    // Coloca un rect con ancla y pivote en 'ancla', en la posición indicada
    private void Colocar(RectTransform rt, Vector2 ancla, Vector2 posicion, Vector2 tamano)
    {
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = tamano;
        rt.anchoredPosition = posicion;
    }

    private void Estirar(RectTransform rt, float margenX = 0f, float margenY = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margenX, margenY);
        rt.offsetMax = new Vector2(-margenX, -margenY);
    }

    private static float EaseOut(float t) { return 1f - (1f - t) * (1f - t); }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    // "Voz" tipo Star Fox: un pitido corto de onda cuadrada que se repite con tonos al azar
    private AudioClip CrearClipVoz()
    {
        const int frecuenciaMuestreo = 22050;
        int muestras = Mathf.RoundToInt(frecuenciaMuestreo * 0.045f);
        float[] datos = new float[muestras];
        for (int i = 0; i < muestras; i++)
        {
            float t = (float)i / frecuenciaMuestreo;
            float envolvente = 1f - (float)i / muestras;
            float onda = Mathf.Repeat(t * 480f, 1f) < 0.5f ? 1f : -1f;
            datos[i] = onda * 0.25f * envolvente;
        }

        AudioClip clip = AudioClip.Create("VozDialogo", muestras, 1, frecuenciaMuestreo, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
