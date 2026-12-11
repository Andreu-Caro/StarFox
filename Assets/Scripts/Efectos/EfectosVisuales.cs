using UnityEngine;

// Sistema central de efectos visuales del juego (chispas, destellos, explosiones, anillos de recogida).
// Crea las partículas por código, así no hace falta un prefab para cada efecto.
//
// MONTAJE: un objeto vacío "EfectosVisuales" en la escena con este script y, en "Material Particulas",
// un material URP Particles/Unlit aditivo (sirve GlowSB). Si no está en la escena, las llamadas no hacen nada.
//
// Uso desde cualquier script:  EfectosVisuales.Chispas(punto, EfectosVisuales.ColorFuego);
public class EfectosVisuales : MonoBehaviour
{
    public static EfectosVisuales Instancia { get; private set; }

    [Header("Material")]
    public Material materialParticulas;       // Aditivo (p. ej. GlowSB)

    [Header("Ajustes globales")]
    [Range(0f, 3f)] public float multiplicadorTamano = 1f;
    [Range(0f, 3f)] public float multiplicadorCantidad = 1f;
    [Range(0f, 2f)] public float multiplicadorSacudida = 1f;
    public int maximoParticulasPorEfecto = 120;

    // Colores estilo Star Fox
    public static readonly Color ColorFuego = new Color(1f, 0.55f, 0.15f);
    public static readonly Color ColorChispa = new Color(1f, 0.9f, 0.5f);
    public static readonly Color ColorMetal = new Color(0.85f, 0.9f, 1f);
    public static readonly Color ColorLaserEnemigo = new Color(1f, 0.25f, 0.2f);
    public static readonly Color ColorEscudo = new Color(0.4f, 0.7f, 1f);
    public static readonly Color ColorOro = new Color(1f, 0.85f, 0.25f);
    public static readonly Color ColorVerde = new Color(0.35f, 1f, 0.4f);

    void Awake()
    {
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // ================================================================== API pública

    // Chispas que salen disparadas en todas direcciones (impactos de láser, roces...)
    public static void Chispas(Vector3 posicion, Color color, int cantidad = 12, float velocidad = 14f, float tamano = 0.25f, float vida = 0.35f)
    {
        if (!Disponible()) return;
        Instancia.CrearChispas(posicion, color, cantidad, velocidad, tamano, vida, 0.5f, null);
    }

    // Chispas en forma de cono hacia una dirección (p. ej. rebotando en una pared)
    public static void ChispasDireccionales(Vector3 posicion, Vector3 direccion, Color color, int cantidad = 16, float velocidad = 16f)
    {
        if (!Disponible()) return;
        Instancia.CrearChispas(posicion, color, cantidad, velocidad, 0.3f, 0.4f, 1.2f, direccion.normalized);
    }

    // Destello breve (un "flash" de luz)
    public static void Destello(Vector3 posicion, Color color, float tamano = 2f, float duracion = 0.12f)
    {
        if (!Disponible()) return;
        Instancia.CrearDestello(posicion, color, tamano, duracion);
    }

    // Explosión completa: destello + bola de fuego + chispas + brasas que caen
    public static void Explosion(Vector3 posicion, float escala = 1f)
    {
        if (!Disponible()) return;
        Instancia.CrearExplosion(posicion, escala);
    }

    // Efecto de recogida de ítem: anillo de partículas que se expande + destello + chispas
    public static void Recogida(Vector3 posicion, Color color, float escala = 1f)
    {
        if (!Disponible()) return;
        Instancia.CrearRecogida(posicion, color, escala);
    }

    // Sacudida de cámara (0 = nada, 1 = máxima). Si se pasa un punto, se atenúa con la distancia a la cámara.
    public static void Sacudir(float cantidad, Vector3? origen = null, float distanciaMaxima = 80f)
    {
        float mult = Instancia != null ? Instancia.multiplicadorSacudida : 1f;
        if (origen.HasValue && Camera.main != null)
        {
            float d = Vector3.Distance(origen.Value, Camera.main.transform.position);
            cantidad *= Mathf.Clamp01(1f - d / distanciaMaxima);
        }
        if (cantidad > 0.01f) SacudidaCamara.Sacudir(cantidad * mult);
    }

    public static Color ColorDeItem(TipoItem tipo)
    {
        switch (tipo)
        {
            case TipoItem.SupplyRing: return ColorMetal;   // Anillo plateado
            case TipoItem.AnilloOro: return ColorOro;
            case TipoItem.LaserUpgrade: return ColorVerde;
            case TipoItem.Bomba: return ColorLaserEnemigo;
            default: return ColorEscudo;
        }
    }

    private static bool Disponible()
    {
        return Instancia != null && Instancia.materialParticulas != null;
    }

    // ================================================================== Construcción de efectos

    private void CrearChispas(Vector3 pos, Color color, int cantidad, float velocidad, float tamano, float vida, float gravedad, Vector3? direccion)
    {
        int n = Cantidad(cantidad);
        ParticleSystem ps = NuevoSistema("Chispas", pos, vida * 1.5f, gravedad, true);

        ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
        for (int i = 0; i < n; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            if (direccion.HasValue)
                dir = (direccion.Value + Random.insideUnitSphere * 0.7f).normalized;

            ep.position = pos;
            ep.velocity = dir * velocidad * Random.Range(0.5f, 1.2f);
            ep.startSize = tamano * Random.Range(0.6f, 1.2f) * multiplicadorTamano;
            ep.startLifetime = vida * Random.Range(0.6f, 1.3f);
            ep.startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.4f));
            ps.Emit(ep, 1);
        }

        Finalizar(ps, vida * 1.5f);
    }

    private void CrearDestello(Vector3 pos, Color color, float tamano, float duracion)
    {
        ParticleSystem ps = NuevoSistema("Destello", pos, duracion, 0f, false);

        // El destello crece y se apaga muy rápido
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.2f)));

        ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
        {
            position = pos,
            velocity = Vector3.zero,
            startSize = tamano * multiplicadorTamano,
            startLifetime = duracion,
            startColor = Color.Lerp(color, Color.white, 0.5f)
        };
        ps.Emit(ep, 1);

        Finalizar(ps, duracion);
    }

    private void CrearExplosion(Vector3 pos, float escala)
    {
        // 1. Destello blanco-naranja
        CrearDestello(pos, ColorFuego, 6f * escala, 0.15f);

        // 2. Bola de fuego: partículas grandes y lentas que crecen y se apagan
        ParticleSystem fuego = NuevoSistema("BolaFuego", pos, 0.7f, -0.2f, false);
        ParticleSystem.SizeOverLifetimeModule sol = fuego.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.2f)));

        ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
        int nFuego = Cantidad(Mathf.RoundToInt(10 * Mathf.Clamp(escala, 0.5f, 2f)));
        for (int i = 0; i < nFuego; i++)
        {
            ep.position = pos + Random.insideUnitSphere * 0.6f * escala;
            ep.velocity = Random.onUnitSphere * Random.Range(1f, 4f) * escala;
            ep.startSize = Random.Range(1.5f, 2.8f) * escala * multiplicadorTamano;
            ep.startLifetime = Random.Range(0.35f, 0.7f);
            ep.startColor = Color.Lerp(ColorFuego, new Color(1f, 0.25f, 0.05f), Random.value);
            fuego.Emit(ep, 1);
        }
        Finalizar(fuego, 0.7f);

        // 3. Chispas rápidas
        CrearChispas(pos, ColorChispa, Mathf.RoundToInt(22 * escala), 18f * Mathf.Sqrt(escala), 0.3f * escala, 0.45f, 0.6f, null);

        // 4. Brasas que caen despacio (más vida y gravedad)
        CrearChispas(pos, ColorFuego, Mathf.RoundToInt(10 * escala), 7f * Mathf.Sqrt(escala), 0.2f * escala, 1.1f, 2.5f, Vector3.up);
    }

    private void CrearRecogida(Vector3 pos, Color color, float escala)
    {
        CrearDestello(pos, color, 4f * escala, 0.2f);

        // Anillo de partículas que se expande mirando a la cámara
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 derecha = cam != null ? cam.right : Vector3.right;
        Vector3 arriba = cam != null ? cam.up : Vector3.up;

        ParticleSystem ps = NuevoSistema("AnilloRecogida", pos, 0.5f, 0f, false);
        int n = Cantidad(28);
        ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
        for (int i = 0; i < n; i++)
        {
            float a = (float)i / n * Mathf.PI * 2f;
            Vector3 dir = derecha * Mathf.Cos(a) + arriba * Mathf.Sin(a);
            ep.position = pos + dir * 0.3f * escala;
            ep.velocity = dir * 9f * escala;
            ep.startSize = 0.45f * escala * multiplicadorTamano;
            ep.startLifetime = 0.45f;
            ep.startColor = color;
            ps.Emit(ep, 1);
        }
        Finalizar(ps, 0.5f);

        // Chispitas que suben
        CrearChispas(pos, Color.Lerp(color, Color.white, 0.5f), 14, 5f * escala, 0.2f * escala, 0.7f, -0.6f, Vector3.up);
    }

    // ================================================================== Utilidades

    private int Cantidad(int baseCantidad)
    {
        return Mathf.Clamp(Mathf.RoundToInt(baseCantidad * multiplicadorCantidad), 1, maximoParticulasPorEfecto);
    }

    // Crea un ParticleSystem vacío (sin emisión automática) en el que emitimos a mano con Emit()
    private ParticleSystem NuevoSistema(string nombre, Vector3 pos, float vidaMax, float gravedad, bool estirado)
    {
        GameObject go = new GameObject("FX_" + nombre);
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = Mathf.Max(0.05f, vidaMax);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravedad;
        main.maxParticles = maximoParticulasPorEfecto * 2;
        main.startSpeed = 0f;

        ParticleSystem.EmissionModule em = ps.emission;
        em.enabled = false;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = false;

        // Se desvanecen al final de su vida
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        if (estirado)
        {
            // Las chispas se encogen mientras vuelan
            ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));
        }

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = materialParticulas;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (estirado)
        {
            r.renderMode = ParticleSystemRenderMode.Stretch;   // Chispas alargadas en la dirección del movimiento
            r.velocityScale = 0.04f;
            r.lengthScale = 1.5f;
        }
        else
        {
            r.renderMode = ParticleSystemRenderMode.Billboard;
        }

        ps.Play();
        return ps;
    }

    private void Finalizar(ParticleSystem ps, float vida)
    {
        Destroy(ps.gameObject, vida + 0.5f);
    }
}
