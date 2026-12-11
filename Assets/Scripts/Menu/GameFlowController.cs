using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;


public class GameFlowController : MonoBehaviour
{
    public string menuSceneName = "MainMenu";
    public string gameSceneName = "SampleScene";

    public GameObject panelPausa;
    public GameObject panelFinPartida;
    public TMP_Text textoResultado;

    [Header("Audio de los menús (pausa y fin de partida)")]
    public AudioSource sfxSource;               // Opcional: si se deja vacío se crea uno solo
    public AudioClip sonidoHover;               // Los mismos clips que en MainMenuController
    public AudioClip sonidoClick;
    [Range(0f, 1f)] public float volumenSfx = 0.8f;
    public float delayCambioEscena = 0.12f;

    private bool estaPausado = false;
    private bool partidaTerminada = false;
    private bool cambiandoEscena = false;


    private struct EstadoControl
    {
        public Behaviour componente;
        public bool estabaActivo;
    }

    private readonly List<EstadoControl> controlesBloqueados = new List<EstadoControl>();

    void Awake()
    {
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f; // Sonido 2D de interfaz
        }
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (panelPausa != null) panelPausa.SetActive(false);
        if (panelFinPartida != null) panelFinPartida.SetActive(false);
    }

    void Update()
    {
        if (partidaTerminada) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (estaPausado)
                Reanudar();
            else
                Pausar();
        }
    }

    public void ReproducirHover()
    {
        if (sfxSource != null && sonidoHover != null)
            sfxSource.PlayOneShot(sonidoHover, volumenSfx);
    }

    public void ReproducirClick()
    {
        if (sfxSource != null && sonidoClick != null)
            sfxSource.PlayOneShot(sonidoClick, volumenSfx);
    }

    public void Pausar()
    {
        if (partidaTerminada) return;

        estaPausado = true;
        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        BloquearControlJugador();

        if (panelPausa != null) panelPausa.SetActive(true);
    }

    public void Reanudar()
    {
        ReproducirClick();
        estaPausado = false;
        Time.timeScale = 1f;
        DesbloquearControlJugador();

        if (panelPausa != null) panelPausa.SetActive(false);
    }

    public void ReiniciarPartida()
    {
        ReproducirClick();
        StartCoroutine(CargarEscenaConDelay(gameSceneName));
    }

    public void IrAlMenuPrincipal()
    {
        ReproducirClick();
        StartCoroutine(CargarEscenaConDelay(menuSceneName));
    }

    private IEnumerator CargarEscenaConDelay(string escena)
    {
        if (cambiandoEscena) yield break;
        cambiandoEscena = true;

        if (delayCambioEscena > 0f)
            yield return new WaitForSecondsRealtime(delayCambioEscena);

        Time.timeScale = 1f;
        SceneManager.LoadScene(escena);
    }

    public void MostrarVictoria()
    {
        MostrarFinPartida("¡Felicidades GANASTE!");
    }

    public void MostrarDerrota()
    {
        MostrarFinPartida("GAME OVER");
    }

    private void MostrarFinPartida(string mensaje)
    {
        partidaTerminada = true;
        estaPausado = false;
        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        BloquearControlJugador();

        if (panelPausa != null) panelPausa.SetActive(false);
        if (panelFinPartida != null) panelFinPartida.SetActive(true);
        if (textoResultado != null) textoResultado.text = mensaje;
    }

    private void BloquearControlJugador()
    {
        if (controlesBloqueados.Count > 0) return;

        Behaviour[] controles =
        {
            FindFirstObjectByType<LaserShoot>(),      // disparo, carga y bombas
            FindFirstObjectByType<CrosshairFollow>(), // movimiento de la mira
            FindFirstObjectByType<MoveShip>()         // movimiento y barrel roll
        };

        foreach (Behaviour c in controles)
        {
            if (c == null) continue;
            controlesBloqueados.Add(new EstadoControl { componente = c, estabaActivo = c.enabled });
            c.enabled = false;
        }
    }

    private void DesbloquearControlJugador()
    {
        foreach (EstadoControl e in controlesBloqueados)
        {
            if (e.componente != null)
                e.componente.enabled = e.estabaActivo;
        }
        controlesBloqueados.Clear();
    }
}