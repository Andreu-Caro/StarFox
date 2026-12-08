using System.Collections;
using UnityEngine;

// Animación de muerte de los enemigos (en vez de desaparecer de golpe).
// - Caida:     la nave pierde el control, gira sobre sí misma y cae soltando pequeñas explosiones (estilo Star Fox).
// - Torreta:   tiembla, suelta varias explosiones, se inclina y se hunde.
// - Inmediata: explota al momento con un pequeño "pop" (p. ej. al chocar contra el jugador).
// Uso desde el enemigo:  AnimacionMuerteEnemigo.Iniciar(gameObject, AnimacionMuerteEnemigo.Tipo.Caida, explosionPrefab, sonidoExplosion);
public class AnimacionMuerteEnemigo : MonoBehaviour
{
    public enum Tipo { Caida, Torreta, Inmediata }

    private Tipo tipo;
    private GameObject explosionPrefab;
    private AudioClip sonido;
    private float escala = 1f;

    public static void Iniciar(GameObject enemigo, Tipo tipo, GameObject explosionPrefab, AudioClip sonido, float escalaExplosion = 1f)
    {
        if (enemigo == null) return;

        FlashGolpe flash = enemigo.GetComponent<FlashGolpe>();
        if (flash != null) flash.Restaurar();

        // Paramos toda la lógica del enemigo (movimiento, disparos, ráfagas...) y sus colisiones
        foreach (MonoBehaviour mb in enemigo.GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            mb.StopAllCoroutines();
            mb.enabled = false;
        }
        foreach (Collider c in enemigo.GetComponentsInChildren<Collider>())
            c.enabled = false;

        Rigidbody rb = enemigo.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        AnimacionMuerteEnemigo anim = enemigo.AddComponent<AnimacionMuerteEnemigo>();
        anim.tipo = tipo;
        anim.explosionPrefab = explosionPrefab;
        anim.sonido = sonido;
        anim.escala = escalaExplosion;
    }

    void Start()
    {
        // Restablece el color por si la muerte llegó en mitad de un parpadeo de golpe
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.SetPropertyBlock(null);

        switch (tipo)
        {
            case Tipo.Caida: StartCoroutine(Caida()); break;
            case Tipo.Torreta: StartCoroutine(Torreta()); break;
            default: StartCoroutine(Inmediata()); break;
        }
    }

    // ------------------------------------------------------------------ Tipos de muerte

    private IEnumerator Caida()
    {
        Explotar(transform.position, 0.45f);
        Destello(0.1f);

        // Sigue viniendo hacia el jugador, con un empujón lateral y hacia arriba al recibir el golpe final
        Vector3 velocidad = new Vector3(Random.Range(-6f, 6f), Random.Range(2f, 5f), -8f);
        float giroAlabeo = Random.value < 0.5f ? -720f : 720f;
        float duracion = 1.1f;
        float t = 0f;
        float siguientePuff = 0.12f;

        while (t < duracion)
        {
            float dt = Time.deltaTime;
            t += dt;

            velocidad += Vector3.down * 22f * dt;
            transform.position += velocidad * dt;
            transform.Rotate(Vector3.forward, giroAlabeo * dt, Space.Self);  // Gira sin control
            transform.Rotate(Vector3.right, 90f * dt, Space.Self);           // Pica de morro

            if (t >= siguientePuff)
            {
                siguientePuff = t + 0.12f;
                Explotar(transform.position + Random.insideUnitSphere * 0.5f, 0.3f);
            }

            // Si toca el suelo antes de tiempo, explota ya
            if (Physics.Raycast(transform.position, Vector3.down, 0.6f, ~0, QueryTriggerInteraction.Ignore))
                break;

            yield return null;
        }

        ExplosionFinal();
        yield return Encoger(0.12f);
        Destroy(gameObject);
    }

    private IEnumerator Torreta()
    {
        Destello(0.1f);
        Vector3 posBase = transform.position;

        // Tiembla mientras van saltando explosiones pequeñas
        float t = 0f;
        float siguientePuff = 0f;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            transform.position = posBase + Random.insideUnitSphere * 0.15f;

            if (t >= siguientePuff)
            {
                siguientePuff = t + 0.22f;
                Explotar(posBase + Vector3.up * 1.5f + Random.insideUnitSphere * 1f, 0.4f);
            }
            yield return null;
        }

        ExplosionFinal();

        // Se inclina hacia un lado y se hunde
        Vector3 ejeInclinacion = Random.value < 0.5f ? Vector3.forward : Vector3.right;
        Quaternion rotInicio = transform.rotation;
        Quaternion rotFin = rotInicio * Quaternion.AngleAxis(Random.value < 0.5f ? -25f : 25f, ejeInclinacion);
        Vector3 escalaInicio = transform.localScale;

        t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            float k = t / 0.6f;
            transform.rotation = Quaternion.Slerp(rotInicio, rotFin, k);
            transform.position = posBase + Vector3.down * 1.5f * k;
            transform.localScale = Vector3.Lerp(escalaInicio, escalaInicio * 0.6f, k);
            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator Inmediata()
    {
        ExplosionFinal();
        yield return Encoger(0.15f);
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ Utilidades

    private void ExplosionFinal()
    {
        Explotar(transform.position, 1f);
        EfectosVisuales.Explosion(transform.position, tipo == Tipo.Torreta ? 1.3f : 1f);
        EfectosVisuales.Sacudir(0.15f, transform.position, 60f);
        // Sonido propio del enemigo o, si no tiene, el del GestorAudio
        AudioClip porDefecto = null;
        if (GestorAudio.Instancia != null)
        {
            porDefecto = GestorAudio.Instancia.explosionEnemigo;
            if (tipo == Tipo.Torreta && GestorAudio.Instancia.explosionTorreta != null)
                porDefecto = GestorAudio.Instancia.explosionTorreta;
        }
        GestorAudio.Sonar(sonido, porDefecto, transform.position);
    }

    // Crece un poco y desaparece encogiéndose (mejor que desaparecer de golpe)
    private IEnumerator Encoger(float duracion)
    {
        Vector3 inicio = transform.localScale;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float k = t / duracion;
            float f = k < 0.3f ? Mathf.Lerp(1f, 1.3f, k / 0.3f) : Mathf.Lerp(1.3f, 0f, (k - 0.3f) / 0.7f);
            transform.localScale = inicio * f;
            yield return null;
        }
    }

    private void Destello(float duracion)
    {
        StartCoroutine(DestelloRutina(duracion));
    }

    private IEnumerator DestelloRutina(float duracion)
    {
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        Renderer[] rs = GetComponentsInChildren<Renderer>();
        foreach (Renderer r in rs)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", Color.white * 2f);
            mpb.SetColor("_Color", Color.white * 2f);
            r.SetPropertyBlock(mpb);
        }
        yield return new WaitForSeconds(duracion);
        foreach (Renderer r in rs)
            if (r != null) r.SetPropertyBlock(null);
    }

    // Instancia la explosión a un tamaño relativo. BigExplosion usa ExplosionPulse (que fija su propia escala),
    // así que en ese caso escalamos su maxScale en vez del transform.
    private void Explotar(Vector3 posicion, float factor)
    {
        if (factor < 1f)
            EfectosVisuales.Chispas(posicion, EfectosVisuales.ColorFuego, 6, 6f, 0.3f, 0.4f);

        if (explosionPrefab == null) return;

        GameObject e = Instantiate(explosionPrefab, posicion, Random.rotation);
        float f = factor * escala;

        ExplosionPulse pulso = e.GetComponent<ExplosionPulse>();
        if (pulso != null)
        {
            pulso.maxScale *= f;
            if (factor < 1f)
            {
                pulso.growDuration *= 0.6f;
                pulso.shrinkDuration *= 0.6f;
            }
        }
        else
        {
            e.transform.localScale *= f;
        }

        Destroy(e, 4f);
    }
}
