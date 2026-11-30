// Interfaz común para todo lo que puede recibir daño del jugador
// (enemigos, boss y sus partes). Así los láseres y las bombas no
// necesitan conocer cada tipo de enemigo concreto.
public interface IDaniable
{
    void RecibirDanio(int cantidad);
}
