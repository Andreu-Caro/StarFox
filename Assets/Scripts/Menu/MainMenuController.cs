using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public string gameSceneName = "SampleScene";

    public GameObject panelMenuPrincipal;
    public GameObject panelInstrucciones;
    public GameObject panelCreditos;

    public GameObject[] paginasInstrucciones;
    public GameObject botonPrev;
    public GameObject botonNext;

    public AudioSource musicaSource;
    public AudioSource sfxSource;
    public AudioClip musicaFondo;
    public AudioClip sonidoHover;
    public AudioClip sonidoClick;

    [Range(0f, 1f)] public float volumenMusica = 0.5f;
    [Range(0f, 1f)] public float volumenSfx = 0.8f;

    public float delayCambioEscena = 0.12f;

    private int indicePaginaActual = 0;

    void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale = 1f;
        ConfigurarMusicaFondo();
        MostrarMenuPrincipal();
    }

    private void ConfigurarMusicaFondo()
    {
        if (musicaSource == null || musicaFondo == null) return;

        musicaSource.clip = musicaFondo;
        musicaSource.loop = true;
        musicaSource.volume = volumenMusica;
        musicaSource.playOnAwake = false;

        if (!musicaSource.isPlaying)
        {
            musicaSource.Play();
        }
    }

    public void ReproducirHover()
    {
        if (sfxSource != null && sonidoHover != null)
        {
            sfxSource.PlayOneShot(sonidoHover, volumenSfx);
        }
    }

    public void ReproducirClick()
    {
        if (sfxSource != null && sonidoClick != null)
        {
            sfxSource.PlayOneShot(sonidoClick, volumenSfx);
        }
    }

    public void Jugar()
    {
        ReproducirClick();
        StartCoroutine(CargarEscenaConDelay());
    }

    private IEnumerator CargarEscenaConDelay()
    {
        if (delayCambioEscena > 0f)
        {
            yield return new WaitForSecondsRealtime(delayCambioEscena);
        }

        SceneManager.LoadScene(gameSceneName);
    }

    public void MostrarMenuPrincipal()
    {
        if (panelMenuPrincipal != null) panelMenuPrincipal.SetActive(true);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(false);
        if (panelCreditos != null) panelCreditos.SetActive(false);
    }

    public void BotonVolverMenuPrincipal()
    {
        ReproducirClick();
        MostrarMenuPrincipal();
    }

    public void AbrirInstrucciones()
    {
        ReproducirClick();
        if (panelMenuPrincipal != null) panelMenuPrincipal.SetActive(false);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(true);
        if (panelCreditos != null) panelCreditos.SetActive(false);

        MostrarPaginaInstrucciones(0);
    }

    public void SiguientePaginaInstrucciones()
    {
        if (paginasInstrucciones == null || paginasInstrucciones.Length == 0) return;

        if (indicePaginaActual < paginasInstrucciones.Length - 1)
        {
            ReproducirClick();
            MostrarPaginaInstrucciones(indicePaginaActual + 1);
        }
    }

    public void AnteriorPaginaInstrucciones()
    {
        if (paginasInstrucciones == null || paginasInstrucciones.Length == 0) return;

        if (indicePaginaActual > 0)
        {
            ReproducirClick();
            MostrarPaginaInstrucciones(indicePaginaActual - 1);
        }
    }

    private void MostrarPaginaInstrucciones(int nuevoIndice)
    {
        if (paginasInstrucciones == null || paginasInstrucciones.Length == 0) return;

        indicePaginaActual = Mathf.Clamp(nuevoIndice, 0, paginasInstrucciones.Length - 1);

        for (int i = 0; i < paginasInstrucciones.Length; i++)
        {
            if (paginasInstrucciones[i] != null)
            {
                paginasInstrucciones[i].SetActive(i == indicePaginaActual);
            }
        }
        if (botonPrev != null)
        {
            botonPrev.SetActive(indicePaginaActual > 0);
        }
        if (botonNext != null)
        {
            botonNext.SetActive(indicePaginaActual < paginasInstrucciones.Length - 1);
        }
    }

    public void AbrirCreditos()
    {
        ReproducirClick();
        if (panelMenuPrincipal != null) panelMenuPrincipal.SetActive(false);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(false);
        if (panelCreditos != null) panelCreditos.SetActive(true);
    }

    public void Salir()
    {
        StartCoroutine(SalirTrasSonido());
    }

    private IEnumerator SalirTrasSonido()
    {
        ReproducirClick();

        float espera = 0.15f;
        if (sonidoClick != null)
        {
            espera = Mathf.Max(espera, sonidoClick.length);
        }

        yield return new WaitForSecondsRealtime(espera);

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}