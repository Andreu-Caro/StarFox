using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gestor central de audio del nivel.
// - Música: nivel → boss (con fundido) → jingle de victoria / game over. Baja de volumen en pausa.
// - Efectos: una "biblioteca" de sonidos para todos los eventos del juego. Cualquier script los lanza con
//   GestorAudio.Sonar(GestorAudio.Instancia.explosionEnemigo, posicion);
// - Si un prefab tiene su propio sonido asignado (p. ej. sonidoExplosion de un enemigo), se usa ese;
//   el del gestor solo es el sonido por defecto.
// - Los efectos se oyen en 2D (como en Star Fox) pero con un poco de paneo izquierda/derecha según la pantalla.
//
// MONTAJE: un objeto vacío "GestorAudio" en la escena del nivel con este script y los clips asignados.
public class GestorAudio : MonoBehaviour
{
    public static GestorAudio Instancia { get; private set; }

    [Header("Volúmenes")]
    [Range(0f, 1f)] public float volumenMusica = 0.55f;
    [Range(0f, 1f)] public float volumenEfectos = 0.9f;
    [Range(0f, 1f)] public float volumenMusicaEnPausa = 0.2f;
    public float duracionFundido = 1.5f;

    [Header("Música")]
    public AudioClip musicaNivel;            // Tema de Corneria
    public AudioClip musicaBoss;
    public AudioClip jingleVictoria;
    public AudioClip jingleGameOver;

    [Header("Nave del jugador")]
    public AudioClip impactoNave;            // Bala o golpe que resta escudo
    public AudioClip choqueNave;             // Contra un edificio u obstáculo
    public AudioClip desvioTonel;            // Golpe desviado con el barrel roll
    public AudioClip alarmaEscudoBajo;       // Pitido que se repite con el escudo bajo
    public AudioClip explosionNave;          // Si SistemaEscudoYVidas no tiene sonidoDestruccion
    [Range(0f, 0.5f)] public float umbralAlarma = 0.25f;
    public float intervaloAlarma = 0.9f;

    [Header("Disparos")]
    public AudioClip impactoLaserEnemigo;    // El láser del jugador da a un enemigo
    public AudioClip impactoLaserEscenario;  // El láser del jugador da a un edificio
    public AudioClip disparoEnemigo;

    [Header("Enemigos")]
    public AudioClip golpeEnemigo;           // Recibe un impacto sin morir
    public AudioClip explosionEnemigo;
    public AudioClip explosionTorreta;       // Si está vacío se usa explosionEnemigo
    public AudioClip cargaKamikaze;

    [Header("Ítems")]
    public AudioClip recogidaSupplyRing;
    public AudioClip recogidaLaser;
    public AudioClip recogidaBomba;
    public AudioClip recogidaVida;
    public AudioClip recogidaAnilloOro;      // Si está vacío se usa el del Supply Ring

    [Header("Nivel")]
    public AudioClip checkpoint;
    public AudioClip edificioCayendo;
    public AudioClip edificioImpacto;
    public AudioClip bonusHit;               // Mensaje "HIT +N"
    public AudioClip puertaActivada;         // La puerta blindada se ilumina antes de abrirse
    public AudioClip puertaAbriendo;         // Las hojas se deslizan

    [Header("Boss (si el boss no tiene sus propios sonidos)")]
    public AudioClip bossAlerta;             // Al aparecer
    public AudioClip bossDisparo;
    public AudioClip bossImpacto;
    public AudioClip bossCambioFase;
    public AudioClip bossExplosion;

    [Header("Interfaz")]
    public AudioClip pausa;

    // ------------------------------------------------------------------ Interno
    private AudioSource musicaA, musicaB, fuenteJingle;
    private AudioSource musicaActual;
    private readonly List<AudioSource> pool = new List<AudioSource>();
    private readonly Dictionary<AudioClip, float> ultimoUso = new Dictionary<AudioClip, float>();
    private const int tamanoPool = 16;
    private const float separacionMinima = 0.05f;   // Evita que un mismo sonido se acumule 20 veces en un frame

    private SistemaEscudoYVidas salud;
    private float proximaAlarma = 0f;
    private bool enPausa = false;
    private bool musicaTerminada = false;
    private Coroutine fundido;

    // ================================================================== API estática

    // Reproduce un efecto. Si se pasa una posición, se panea un poco a izquierda/derecha según la pantalla.
    public static void Sonar(AudioClip clip, Vector3? posicion = null, float volumen = 1f, float variacionTono = 0.06f)
    {
        if (clip == null || Instancia == null) return;
        Instancia.Reproducir(clip, posicion, volumen, variacionTono);
    }

    // Igual, pero usando el primer clip que no sea nulo (el del prefab tiene prioridad sobre el del gestor)
    public static void Sonar(AudioClip propio, AudioClip porDefecto, Vector3? posicion = null, float volumen = 1f)
    {
        if (propio != null)
        {
            if (Instancia != null) Instancia.Reproducir(propio, posicion, volumen, 0.06f);
            else if (posicion.HasValue) AudioSource.PlayClipAtPoint(propio, posicion.Value, volumen);
            return;
        }
        Sonar(porDefecto, posicion, volumen);
    }

    public static void CambiarMusica(AudioClip clip)
    {
        if (Instancia != null) Instancia.FundirA(clip);
    }

    // ================================================================== Ciclo de vida

    void Awake()
    {
        Instancia = this;

        musicaA = NuevaFuente("MusicaA", true);
        musicaB = NuevaFuente("MusicaB", true);
        fuenteJingle = NuevaFuente("Jingle", false);
        for (int i = 0; i < tamanoPool; i++) pool.Add(NuevaFuente("SFX_" + i, false));
    }

    void OnEnable()
    {
        BossFinal.OnBossActivado += AlActivarseBoss;
        BossFinal.OnBossDerrotado += AlDerrotarBoss;
        SistemaEscudoYVidas.OnVidaPerdida += AlPerderVida;
    }

    void OnDisable()
    {
        BossFinal.OnBossActivado -= AlActivarseBoss;
        BossFinal.OnBossDerrotado -= AlDerrotarBoss;
        SistemaEscudoYVidas.OnVidaPerdida -= AlPerderVida;
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        salud = FindFirstObjectByType<SistemaEscudoYVidas>();

        if (musicaNivel != null)
        {
            musicaActual = musicaA;
            musicaA.clip = musicaNivel;
            musicaA.volume = 0f;
            musicaA.Play();
            fundido = StartCoroutine(FundirVolumen(musicaA, volumenMusica, 1f));
        }
    }

    void Update()
    {
        // Pausa: GameFlowController pone timeScale a 0. Bajamos la música y suena el efecto de pausa.
        bool pausadoAhora = Time.timeScale == 0f && !musicaTerminada;
        if (pausadoAhora != enPausa)
        {
            enPausa = pausadoAhora;
            if (enPausa && pausa != null) fuenteJingle.PlayOneShot(pausa, volumenEfectos);
            if (musicaActual != null && fundido == null)
                musicaActual.volume = enPausa ? volumenMusica * volumenMusicaEnPausa : volumenMusica;
        }

        // Alarma de escudo bajo (pitidos repetidos, como en Star Fox)
        if (salud != null && alarmaEscudoBajo != null && !enPausa && !salud.EstaDestruida && salud.escudoMaximo > 0f)
        {
            float ratio = salud.escudoActual / salud.escudoMaximo;
            if (ratio > 0f && ratio < umbralAlarma && Time.time >= proximaAlarma)
            {
                fuenteJingle.PlayOneShot(alarmaEscudoBajo, volumenEfectos * 0.7f);
                proximaAlarma = Time.time + intervaloAlarma;
            }
        }
    }

    // ================================================================== Eventos

    private void AlActivarseBoss()
    {
        AudioClip clip = musicaBoss;
        if (clip == null)
        {
            BossFinal boss = FindFirstObjectByType<BossFinal>();
            if (boss != null) clip = boss.musicaBoss;
        }
        if (clip != null) FundirA(clip);
        Sonar(bossAlerta);
    }

    private void AlDerrotarBoss()
    {
        musicaTerminada = true;
        StartCoroutine(TocarJingle(jingleVictoria, 2.5f));
    }

    private void AlPerderVida(int vidasRestantes)
    {
        if (vidasRestantes > 0) return;
        musicaTerminada = true;
        StartCoroutine(TocarJingle(jingleGameOver, 1.5f));
    }

    // ================================================================== Música

    private void FundirA(AudioClip clip)
    {
        if (clip == null || (musicaActual != null && musicaActual.clip == clip)) return;

        AudioSource nueva = musicaActual == musicaA ? musicaB : musicaA;
        AudioSource vieja = musicaActual;

        nueva.clip = clip;
        nueva.volume = 0f;
        nueva.Play();
        musicaActual = nueva;

        if (fundido != null) StopCoroutine(fundido);
        fundido = StartCoroutine(Cruzar(vieja, nueva));
    }

    private IEnumerator Cruzar(AudioSource vieja, AudioSource nueva)
    {
        float t = 0f;
        float volVieja = vieja != null ? vieja.volume : 0f;
        while (t < duracionFundido)
        {
            t += Time.unscaledDeltaTime;
            float k = t / duracionFundido;
            if (vieja != null) vieja.volume = Mathf.Lerp(volVieja, 0f, k);
            nueva.volume = Mathf.Lerp(0f, volumenMusica, k);
            yield return null;
        }
        if (vieja != null) vieja.Stop();
        nueva.volume = volumenMusica;
        fundido = null;
    }

    private IEnumerator FundirVolumen(AudioSource fuente, float destino, float duracion)
    {
        float inicio = fuente.volume;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            fuente.volume = Mathf.Lerp(inicio, destino, t / duracion);
            yield return null;
        }
        fuente.volume = destino;
        if (destino <= 0f) fuente.Stop();
        fundido = null;
    }

    private IEnumerator TocarJingle(AudioClip jingle, float retardo)
    {
        // Apaga la música del nivel/boss y, tras un momento, suena el jingle
        if (fundido != null) StopCoroutine(fundido);
        if (musicaActual != null) fundido = StartCoroutine(FundirVolumen(musicaActual, 0f, 1f));

        float t = 0f;
        while (t < retardo) { t += Time.unscaledDeltaTime; yield return null; }

        if (jingle != null) fuenteJingle.PlayOneShot(jingle, volumenMusica * 1.2f);
    }

    // ================================================================== Efectos

    private void Reproducir(AudioClip clip, Vector3? posicion, float volumen, float variacionTono)
    {
        // Mismo sonido demasiado seguido: lo ignoramos
        if (ultimoUso.TryGetValue(clip, out float t) && Time.unscaledTime - t < separacionMinima) return;
        ultimoUso[clip] = Time.unscaledTime;

        AudioSource fuente = FuenteLibre();
        fuente.clip = clip;
        fuente.volume = volumen * volumenEfectos;
        fuente.pitch = 1f + Random.Range(-variacionTono, variacionTono);
        fuente.panStereo = posicion.HasValue ? Paneo(posicion.Value) : 0f;
        fuente.Play();
    }

    private float Paneo(Vector3 posicion)
    {
        Camera cam = Camera.main;
        if (cam == null) return 0f;
        Vector3 vp = cam.WorldToViewportPoint(posicion);
        if (vp.z < 0f) return 0f;
        return Mathf.Clamp((vp.x - 0.5f) * 1.2f, -0.6f, 0.6f);
    }

    private AudioSource FuenteLibre()
    {
        foreach (AudioSource s in pool)
            if (!s.isPlaying) return s;

        // Todas ocupadas: reutilizamos la que lleve más tiempo sonando
        AudioSource masAntigua = pool[0];
        foreach (AudioSource s in pool)
            if (s.time > masAntigua.time) masAntigua = s;
        return masAntigua;
    }

    private AudioSource NuevaFuente(string nombre, bool bucle)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = bucle;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = false;
        return s;
    }
}
