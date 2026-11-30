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

    private bool estaPausado = false;
    private bool partidaTerminada = false;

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

    public void Pausar()
    {
        if (partidaTerminada) return;

        estaPausado = true;
        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (panelPausa != null) panelPausa.SetActive(true);
    }

    public void Reanudar()
    {
        estaPausado = false;
        Time.timeScale = 1f;

        if (panelPausa != null) panelPausa.SetActive(false);
    }

    public void ReiniciarPartida()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void IrAlMenuPrincipal()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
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

        if (panelPausa != null) panelPausa.SetActive(false);
        if (panelFinPartida != null) panelFinPartida.SetActive(true);
        if (textoResultado != null) textoResultado.text = mensaje;
    }
}