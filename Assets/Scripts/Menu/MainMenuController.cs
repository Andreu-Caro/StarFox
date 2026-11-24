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

    private int indicePaginaActual = 0;

    void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale = 1f;

        MostrarMenuPrincipal();
    }

    public void Jugar()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void MostrarMenuPrincipal()
    {
        if (panelMenuPrincipal != null) panelMenuPrincipal.SetActive(true);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(false);
        if (panelCreditos != null) panelCreditos.SetActive(false);
    }

    public void AbrirInstrucciones()
    {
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
            MostrarPaginaInstrucciones(indicePaginaActual + 1);
        }
    }

    public void AnteriorPaginaInstrucciones()
    {
        if (paginasInstrucciones == null || paginasInstrucciones.Length == 0) return;

        if (indicePaginaActual > 0)
        {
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
        if (panelMenuPrincipal != null) panelMenuPrincipal.SetActive(false);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(false);
        if (panelCreditos != null) panelCreditos.SetActive(true);
    }

    public void Salir()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}