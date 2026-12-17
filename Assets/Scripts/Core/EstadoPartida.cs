using UnityEngine;
using UnityEngine.SceneManagement;

// Estado que sobrevive a la recarga de la escena.
public static class EstadoPartida
{
    // Índices de punto: 0 = inicio, 1 = checkpoint 1, 2 = checkpoint 2, 3 = boss
    public static int indicePunto = 0;
    public static int vidas = -1;          // -1 = aún sin inicializar
    public static bool recargaPendiente = false;
    public static bool esReaparicion = false;   

    public static void NuevaPartida()
    {
        indicePunto = 0;
        vidas = -1;
        recargaPendiente = false;
    }

    // Recarga la escena actual y hace aparecer la nave en el punto indicado
    public static void RecargarEnPunto(int indice)
    {
        indicePunto = Mathf.Clamp(indice, 0, 3);
        recargaPendiente = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Carga otra escena por nombre si existe en Build Profiles
    public static bool CargarEscenaSiExiste(string nombre)
    {
        if (string.IsNullOrEmpty(nombre)) return false;
        if (!Application.CanStreamedLevelBeLoaded(nombre)) return false;

        recargaPendiente = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nombre);
        return true;
    }
}
