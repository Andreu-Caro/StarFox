using System.Collections;
using UnityEngine;

public enum TipoItem
{
    SupplyRing,   // Restaura parte del escudo
    LaserUpgrade, // Mejora el láser (se pierde al morir)
    Bomba,        // Tercer ítem: +1 bomba
    VidaExtra,    // Opcional: 1-UP, +1 vida
    AnilloOro     // Restaura escudo y llena un hueco del contador: 3 anillos dorados = vida extra
}

// Ítem que se puede recoger con la nave. Sirve tanto para ítems que sueltan los enemigos
// como para ítems colocados a mano en el nivel (p. ej. Supply Rings en el recorrido).
public class ItemRecogible : MonoBehaviour
{
    [Header("Tipo y efecto")]
    public TipoItem tipo = TipoItem.SupplyRing;
    [Tooltip("SupplyRing: puntos de escudo que restaura. Bomba: número de bombas. LaserUpgrade: no se usa.")]
    public float cantidad = 35f;

    [Header("Animación en reposo")]
    public Transform modelo;                       // Parte visual que gira/flota (si vacío, el propio objeto)
    public Vector3 velocidadGiro = new Vector3(0f, 120f, 0f);
    public float amplitudFlotacion = 0.25f;
    public float velocidadFlotacion = 3f;
    public float duracionAparicion = 0.35f;        // "Pop" al aparecer cuando lo suelta un enemigo

    [Header("Imán hacia la nave")]
    public float radioIman = 9f;                   // A esta distancia el ítem va hacia la nave
    public float velocidadIman = 30f;
    public float distanciaDestruccion = -15f;      // Se borra si la nave lo deja atrás

    [Header("Feedback al recoger")]
    public GameObject vfxRecogidaPrefab;
    public AudioClip sonidoRecogida;
    [Range(0f, 1f)] public float volumen = 0.9f;
    public float duracionRecogida = 0.25f;

    // Para que el HUD (o quien sea) pueda reaccionar: SistemaEscudoYVidas/HUD puede suscribirse
    public static System.Action<TipoItem> OnItemRecogido;

    private Transform jugador;
    private SistemaEscudoYVidas salud;
    private LaserShoot laser;
    private Vector3 escalaOriginal;
    private float desfase;
    private bool recogido = false;
    private float tiempoVida = 0f;

    void Awake()
    {
        if (GetComponent<Collider>() == null)
            gameObject.AddComponent<SphereCollider>().radius = 1.5f;

        foreach (Collider c in GetComponents<Collider>())
            c.isTrigger = true;

        if (modelo == null) modelo = transform;
        escalaOriginal = transform.localScale;
        desfase = Random.Range(0f, 10f);
    }

    void Start()
    {
        salud = FindFirstObjectByType<SistemaEscudoYVidas>();
        if (salud != null)
        {
            jugador = salud.transform;
            laser = salud.GetComponent<LaserShoot>();
        }

        if (duracionAparicion > 0f)
            transform.localScale = Vector3.zero;
    }

    void Update()
    {
        if (recogido) return;

        tiempoVida += Time.deltaTime;

        // Aparición con un pequeño rebote (overshoot) en vez de aparecer de golpe
        if (duracionAparicion > 0f && tiempoVida <= duracionAparicion + 0.01f)
        {
            float t = Mathf.Clamp01(tiempoVida / duracionAparicion);
            float rebote = 1f + Mathf.Sin(t * Mathf.PI) * 0.3f;
            transform.localScale = escalaOriginal * t * rebote;
        }

        // Giro y flotación del modelo
        modelo.Rotate(velocidadGiro * Time.deltaTime, Space.Self);
        if (modelo != transform)
        {
            modelo.localPosition = new Vector3(0f, Mathf.Sin((Time.time + desfase) * velocidadFlotacion) * amplitudFlotacion, 0f);
        }

        if (jugador == null) return;

        // Se elimina si la nave ya lo ha dejado atrás
        if (transform.position.z - jugador.position.z < distanciaDestruccion)
        {
            Destroy(gameObject);
            return;
        }

        // Imán: si la nave pasa cerca, el ítem se acerca a ella (hace los drops más fáciles de recoger)
        float distancia = Vector3.Distance(transform.position, jugador.position);
        if (distancia < radioIman)
        {
            transform.position = Vector3.MoveTowards(transform.position, jugador.position, velocidadIman * Time.deltaTime);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (recogido) return;

        SistemaEscudoYVidas s = other.GetComponentInParent<SistemaEscudoYVidas>();
        if (s == null) return;

        salud = s;
        laser = s.GetComponent<LaserShoot>();
        jugador = s.transform;
        Recoger();
    }

    private void Recoger()
    {
        recogido = true;
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;

        AplicarEfecto();

        // Anillo de partículas del color del ítem + destello en la nave
        Color colorItem = EfectosVisuales.ColorDeItem(tipo);
        EfectosVisuales.Recogida(transform.position, colorItem, tipo == TipoItem.SupplyRing ? 1.4f : 1f);
        if (jugador != null) EfectosVisuales.Destello(jugador.position, colorItem, 3f, 0.15f);

        if (vfxRecogidaPrefab != null)
            Destroy(Instantiate(vfxRecogidaPrefab, transform.position, Quaternion.identity), 3f);

        // Sonido propio del ítem o, si no tiene, el del GestorAudio según su tipo
        GestorAudio.Sonar(sonidoRecogida, SonidoPorDefecto(), transform.position, volumen);

        OnItemRecogido?.Invoke(tipo);

        StartCoroutine(AnimacionRecogida());
    }

    private AudioClip SonidoPorDefecto()
    {
        GestorAudio g = GestorAudio.Instancia;
        if (g == null) return null;
        switch (tipo)
        {
            case TipoItem.SupplyRing: return g.recogidaSupplyRing;
            case TipoItem.LaserUpgrade: return g.recogidaLaser;
            case TipoItem.Bomba: return g.recogidaBomba;
            case TipoItem.AnilloOro: return g.recogidaAnilloOro != null ? g.recogidaAnilloOro : g.recogidaSupplyRing;
            default: return g.recogidaVida;
        }
    }

    private void AplicarEfecto()
    {
        switch (tipo)
        {
            case TipoItem.SupplyRing:
                if (salud != null) salud.RecuperarEscudo(cantidad);
                break;

            case TipoItem.LaserUpgrade:
                if (laser != null) laser.MejorarLaser();
                break;

            case TipoItem.Bomba:
                if (laser != null) laser.AddBombs(Mathf.Max(1, Mathf.RoundToInt(cantidad)));
                break;

            case TipoItem.VidaExtra:
                if (salud != null)
                {
                    salud.vidasActuales += Mathf.Max(1, Mathf.RoundToInt(cantidad));
                    EstadoPartida.vidas = salud.vidasActuales;   // Para que se conserve al reaparecer
                }
                break;

            case TipoItem.AnilloOro:
                if (salud != null) salud.RecuperarEscudo(cantidad);
                MarcadorHits.SumarAnilloOro(transform.position);
                break;
        }

    }

    // En vez de desaparecer sin más: el ítem crece un poco y se encoge hacia la nave mientras gira rápido
    private IEnumerator AnimacionRecogida()
    {
        Vector3 escalaInicio = transform.localScale;
        float t = 0f;

        while (t < duracionRecogida)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duracionRecogida);

            float escala = k < 0.4f ? Mathf.Lerp(1f, 1.6f, k / 0.4f) : Mathf.Lerp(1.6f, 0f, (k - 0.4f) / 0.6f);
            transform.localScale = escalaInicio * escala;
            modelo.Rotate(velocidadGiro * 4f * Time.deltaTime, Space.Self);

            if (jugador != null)
                transform.position = Vector3.Lerp(transform.position, jugador.position, k);

            yield return null;
        }

        Destroy(gameObject);
    }
}