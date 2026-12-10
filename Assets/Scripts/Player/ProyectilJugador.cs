using UnityEngine;

// Proyectil del jugador (láser normal y cargado).
// LaserShoot lo añade automáticamente a los prefabs si no lo tienen y le asigna el daño.
// Antes el prefab Blue no tenía ningún script, así que los láseres atravesaban a los enemigos sin hacer nada.
public class ProyectilJugador : MonoBehaviour
{
    public int danio = 10;
    public float radioExplosion = 0f;      // > 0 solo para el disparo cargado (daño en área)
    public GameObject vfxImpactoPrefab;    // Opcional: chispa/explosión pequeña al impactar
    public float duracionVfx = 2f;

    private bool usado = false;
    private Vector3 posicionAnterior;

    void Awake()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.isTrigger = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.useGravity = false;
    }

    void Start()
    {
        posicionAnterior = transform.position;
    }

    // Los láseres van muy rápido (80 u/s): además del trigger lanzamos un rayo entre la posición
    // anterior y la actual para no atravesar enemigos finos entre dos frames de física.
    void FixedUpdate()
    {
        if (usado) return;

        Vector3 actual = transform.position;
        Vector3 delta = actual - posicionAnterior;
        float distancia = delta.magnitude;

        if (distancia > 0.001f)
        {
            RaycastHit[] hits = Physics.RaycastAll(posicionAnterior, delta / distancia, distancia, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (IntentarImpacto(hit.collider, hit.point)) break;
            }
        }

        posicionAnterior = actual;
    }

    void OnTriggerEnter(Collider other)
    {
        IntentarImpacto(other, transform.position);
    }

    // Devuelve true si el proyectil se ha consumido
    private bool IntentarImpacto(Collider other, Vector3 punto)
    {
        if (usado || other == null) return false;

        // Ignora la propia nave, otros proyectiles e ítems
        if (other.GetComponentInParent<SistemaEscudoYVidas>() != null) return false;
        if (other.GetComponentInParent<ProyectilJugador>() != null) return false;
        if (other.GetComponentInParent<ProyectilCargadoAutodirigido>() != null) return false;
        if (other.GetComponentInParent<ItemRecogible>() != null) return false;

        IDaniable objetivo = other.GetComponentInParent<IDaniable>();

        if (objetivo != null)
        {
            // Agrupa los derribos de este disparo para el mensaje "HIT +N"
            MarcadorHits.IniciarAtaque(punto);
            if (radioExplosion > 0f)
                DanioEnArea(punto, radioExplosion, danio);
            else
                objetivo.RecibirDanio(danio);
            MarcadorHits.FinAtaque();

            Consumir(punto, true);
            return true;
        }

        // Choca contra el escenario (edificios, suelo...). Ignoramos triggers como checkpoints u oleadas.
        if (!other.isTrigger)
        {
            if (radioExplosion > 0f) DanioEnArea(punto, radioExplosion, danio);
            Consumir(punto, false);
            return true;
        }

        return false;
    }

    private void Consumir(Vector3 punto, bool contraEnemigo)
    {
        usado = true;

        // Chispas al impactar: amarillas contra enemigos, blancas/grises contra el escenario
        if (radioExplosion > 0f)
        {
            EfectosVisuales.Explosion(punto, 0.8f);
            EfectosVisuales.Sacudir(0.15f, punto);
        }
        else if (contraEnemigo)
        {
            GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.impactoLaserEnemigo : null, punto, 0.6f);
            EfectosVisuales.Chispas(punto, EfectosVisuales.ColorChispa, 10, 12f);
            EfectosVisuales.Destello(punto, EfectosVisuales.ColorChispa, 1.2f, 0.06f);
        }
        else
        {
            GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.impactoLaserEscenario : null, punto, 0.4f);
            EfectosVisuales.Chispas(punto, EfectosVisuales.ColorMetal, 6, 8f, 0.18f);
        }

        if (vfxImpactoPrefab != null)
            Destroy(Instantiate(vfxImpactoPrefab, punto, Quaternion.identity), duracionVfx);

        Destroy(gameObject);
    }

    // Aplica daño una sola vez a cada IDaniable dentro del radio. Lo usan también las bombas.
    public static void DanioEnArea(Vector3 centro, float radio, int cantidad)
    {
        MarcadorHits.IniciarAtaque(centro);   // Bombas y disparo cargado: varios derribos = "HIT +N"
        Collider[] cols = Physics.OverlapSphere(centro, radio, ~0, QueryTriggerInteraction.Collide);
        System.Collections.Generic.HashSet<IDaniable> tocados = new System.Collections.Generic.HashSet<IDaniable>();

        foreach (Collider c in cols)
        {
            if (c.GetComponentInParent<SistemaEscudoYVidas>() != null) continue;

            IDaniable d = c.GetComponentInParent<IDaniable>();
            if (d != null && tocados.Add(d))
            {
                d.RecibirDanio(cantidad);
            }
        }
        MarcadorHits.FinAtaque();
    }
}
