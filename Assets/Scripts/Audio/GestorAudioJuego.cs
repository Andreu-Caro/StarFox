using UnityEngine;

public class GestorAudioJuego : MonoBehaviour
{
    public static GestorAudioJuego Instancia { get; private set; }

    [Header("Música de Fondo")]
    public AudioSource fuenteMusica;
    public AudioClip musicaNivel;
    [Range(0f, 1f)] public float volumenMusica = 0.55f;

    [Header("Alertas Críticas (<= 25) - Dos audios")]
    public AudioSource fuenteAlerta;
    public AudioClip clipAlertaNave;          // Alerta de la nave
    public AudioClip clipEscudosBajos;        // Alerta de "escudos low"
    public bool reproducirAmbosJuntos = false; // false = alterna uno tras otro; true = dispara ambos al entrar
    public float intervaloAlerta = 3.0f;
    [Range(0f, 1f)] public float volumenAlerta = 0.85f;

    [Header("Audio de Muerte (FOX)")]
    public AudioSource fuenteFox;
    public AudioClip clipFoxMuerte;
    [Range(0f, 1f)] public float volumenFox = 1.0f;

    private bool alertaActiva = false;
    private float timerAlerta = 0f;
    private bool usarSegundoClip = false;
    private bool enGameOver = false;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;

        if (fuenteMusica == null) fuenteMusica = gameObject.AddComponent<AudioSource>();
        if (fuenteAlerta == null) fuenteAlerta = gameObject.AddComponent<AudioSource>();
        if (fuenteFox == null) fuenteFox = gameObject.AddComponent<AudioSource>();

        ConfigurarFuente2D(fuenteMusica, loop: true, volumen: volumenMusica);
        ConfigurarFuente2D(fuenteAlerta, loop: false, volumen: volumenAlerta);
        ConfigurarFuente2D(fuenteFox, loop: false, volumen: volumenFox);
    }

    private void ConfigurarFuente2D(AudioSource fuente, bool loop, float volumen)
    {
        if (fuente == null) return;
        fuente.playOnAwake = false;
        fuente.loop = loop;
        fuente.spatialBlend = 0f;
        fuente.volume = volumen;
    }

    void Start()
    {
        enGameOver = false;
        ReproducirMusicaNivel(reiniciarDesdeCero: true);
    }

    void Update()
    {
        if (enGameOver || !alertaActiva || fuenteAlerta == null) return;

        if (!reproducirAmbosJuntos && !fuenteAlerta.isPlaying)
        {
            timerAlerta -= Time.deltaTime;
            if (timerAlerta <= 0f)
            {
                ReproducirAlertaAlternada();
                timerAlerta = intervaloAlerta;
            }
        }
    }

    public void ReproducirMusicaNivel(bool reiniciarDesdeCero = false)
    {
        if (enGameOver || fuenteMusica == null || musicaNivel == null) return;

        fuenteMusica.volume = volumenMusica;
        fuenteMusica.loop = true;

        if (reiniciarDesdeCero || fuenteMusica.clip != musicaNivel)
        {
            fuenteMusica.clip = musicaNivel;
            fuenteMusica.time = 0f;
        }

        if (!fuenteMusica.isPlaying)
        {
            fuenteMusica.Play();
        }
    }

    public void DetenerMusicaNivel()
    {
        if (fuenteMusica != null && fuenteMusica.isPlaying)
        {
            fuenteMusica.Stop();
        }
    }

    public void EstablecerAlertaCritica(bool activa)
    {
        if (enGameOver) activa = false;
        if (activa == alertaActiva) return;

        alertaActiva = activa;

        if (activa)
        {
            usarSegundoClip = false;
            timerAlerta = intervaloAlerta;

            if (reproducirAmbosJuntos)
            {
                if (clipAlertaNave != null) fuenteAlerta.PlayOneShot(clipAlertaNave, volumenAlerta);
                if (clipEscudosBajos != null) fuenteAlerta.PlayOneShot(clipEscudosBajos, volumenAlerta);
            }
            else
            {
                ReproducirAlertaAlternada();
            }
        }
        else
        {
            if (fuenteAlerta != null && fuenteAlerta.isPlaying)
            {
                fuenteAlerta.Stop();
            }
        }
    }

    private void ReproducirAlertaAlternada()
    {
        if (fuenteAlerta == null) return;

        AudioClip clip = null;
        if (clipAlertaNave != null && clipEscudosBajos != null)
        {
            clip = usarSegundoClip ? clipEscudosBajos : clipAlertaNave;
            usarSegundoClip = !usarSegundoClip;
        }
        else
        {
            clip = clipAlertaNave != null ? clipAlertaNave : clipEscudosBajos;
        }

        if (clip != null)
        {
            fuenteAlerta.PlayOneShot(clip, volumenAlerta);
        }
    }

    public void ReproducirAudioMuerteFox()
    {
        EstablecerAlertaCritica(false);
        DetenerMusicaNivel();

        if (fuenteFox != null && clipFoxMuerte != null)
        {
            fuenteFox.Stop();
            fuenteFox.volume = volumenFox;
            fuenteFox.PlayOneShot(clipFoxMuerte, volumenFox);
        }
    }

    public void ResetearParaReaparicion()
    {
        enGameOver = false;
        EstablecerAlertaCritica(false);
        ReproducirMusicaNivel(reiniciarDesdeCero: true);
    }

    public void EntrarGameOver()
    {
        enGameOver = true;
        EstablecerAlertaCritica(false);
        DetenerMusicaNivel();
    }
}