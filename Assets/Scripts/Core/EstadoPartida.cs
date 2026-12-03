using UnityEngine;
using UnityEngine.SceneManagement;

// Estado que sobrevive a la recarga de la escena.
// Al morir (o al pulsar 0-3) recargamos la escena entera para que enemigos,
// oleadas, edificios y boss vuelvan a su estado inicial, y colocamos la nave
// en el punto guardado aquí.
public static class EstadoPartida
{
    // Índices de punto: 0 = inicio, 1 = checkpoint 1, 2 = checkpoint 2, 3 = boss
    public static int indicePunto = 0;
    public static int vidas = -1;          // -1 = aún sin inicializar
    public static bool recargaPendiente = false;
    public static bool esReaparicion = false;   // true si la escena actual se ha cargado al morir o con las teclas 0-3

    // Se llama cuando la escena de juego arranca "de cero" (desde el menú o al darle a Play en el editor).
    // Las vidas quedan a -1 y SistemaEscudoYVidas las inicializa con su valor de vidasIniciales.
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

    // Carga otra escena por nombre si existe en Build Profiles; si no, devuelve false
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
