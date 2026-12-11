using UnityEngine;

public class ProyectilCargadoAutodirigido : MonoBehaviour
{
    [Header("Autoguiado")]
    public float velocidad = 55f;
    public float velocidadGiroObjetivo = 14f;
    public float tiempoVida = 5f;

    [Header("Daño y Área")]
    public int danio = 40;
    public float radioExplosion = 4f;
    public GameObject vfxImpactoPrefab;

    [Header("Chispas al Impactar")]
    public int cantidadChispasEnemigo = 14;
    public int cantidadChispasPared = 10;

    private Transform objetivo;
    private Vector3 direccionActual;
    private Vector3 posicionAnterior;
    private Rigidbody rb;
    private bool yaImpacto;

    public void Inicializar(
        Transform objetivoFijado,
        Vector3 direccionInicial,
        float velocidadBala,
        int danioFinal,
        float radioArea,
        Color colorNivel,
        GameObject vfxImpacto = null)
    {
        objetivo = objetivoFijado;
        direccionActual = direccionInicial.sqrMagnitude > 0.0001f
            ? direccionInicial.normalized
            : transform.forward;

        velocidad = velocidadBala;
        danio = danioFinal;
        radioExplosion = radioArea;
        if (vfxImpacto != null) vfxImpactoPrefab = vfxImpacto;
        posicionAnterior = transform.position;

        AsegurarComponentesBasicos();
        AplicarColor(colorNivel);

        if (rb != null)
            rb.linearVelocity = direccionActual * velocidad;

        transform.rotation = Quaternion.LookRotation(direccionActual);
        Destroy(gameObject, tiempoVida);
    }

    private void AsegurarComponentesBasicos()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        rb.useGravity = false;
        rb.isKinematic = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        SphereCollider col = GetComponent<SphereCollider>();
        if (col == null)
            col = gameObject.AddComponent<SphereCollider>();

        col.isTrigger = true;
        col.radius = Mathf.Max(0.5f, col.radius);
    }

    private void AplicarColor(Color color)
    {
        color.a = 1f;

        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = color;
            if (!ps.isPlaying) ps.Play();
        }

        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
                mpb.SetColor("_BaseColor", color);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color"))
                mpb.SetColor("_Color", color);
            r.SetPropertyBlock(mpb);
        }
    }

    void FixedUpdate()
    {
        if (yaImpacto) return;

        if (objetivo != null && objetivo.gameObject.activeInHierarchy)
        {
            Vector3 haciaObjetivo = (objetivo.position - transform.position).normalized;
            if (haciaObjetivo.sqrMagnitude > 0.0001f)
            {
                direccionActual = Vector3.Slerp(
                    direccionActual,
                    haciaObjetivo,
                    velocidadGiroObjetivo * Time.fixedDeltaTime
                ).normalized;
            }
        }

        transform.rotation = Quaternion.LookRotation(direccionActual);

        if (rb != null)
            rb.linearVelocity = direccionActual * velocidad;
        else
            transform.position += direccionActual * (velocidad * Time.fixedDeltaTime);

        Vector3 actual = transform.position;
        Vector3 delta = actual - posicionAnterior;
        float distancia = delta.magnitude;

        if (distancia > 0.001f && distancia < velocidad * Time.fixedDeltaTime * 4f)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                posicionAnterior,
                delta / distancia,
                distancia,
                ~0,
                QueryTriggerInteraction.Collide
            );
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (IntentarImpacto(hit.collider, hit.point))
                    break;
            }
        }

        posicionAnterior = actual;
    }

    private void OnTriggerEnter(Collider other)
    {
        IntentarImpacto(other, transform.position);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision == null) return;
        Vector3 punto = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        IntentarImpacto(collision.collider, punto);
    }

    private bool IntentarImpacto(Collider other, Vector3 punto)
    {
        if (yaImpacto || other == null) return false;

        // Ignora la propia nave, otros proyectiles e ítems (igual que ProyectilJugador)
        if (other.GetComponentInParent<SistemaEscudoYVidas>() != null) return false;
        if (other.GetComponentInParent<MoveShip>() != null) return false;
        if (other.GetComponentInParent<CrosshairFollow>() != null) return false;
        if (other.GetComponentInParent<ActivadorCheckpoint>() != null) return false;
        if (other.GetComponentInParent<CheckpointVisual>() != null) return false;
        if (other.GetComponentInParent<ProyectilJugador>() != null) return false;
        if (other.GetComponentInParent<ProyectilCargadoAutodirigido>() != null) return false;
        if (other.GetComponentInParent<ItemRecogible>() != null) return false;
        if (other.name.Contains("AimPoint") || other.name.Contains("Arco")) return false;

        IDaniable objetivoDaniable = other.GetComponentInParent<IDaniable>();
        if (objetivoDaniable != null)
        {
            Detonar(punto, other, true);
            return true;
        }

        // Choca contra el escenario (edificios, suelo, paredes...). Ignora triggers como checkpoints u oleadas.
        if (!other.isTrigger)
        {
            Detonar(punto, other, false);
            return true;
        }

        return false;
    }

    private void Detonar(Vector3 punto, Collider golpeado, bool contraEnemigo)
    {
        yaImpacto = true;

        if (radioExplosion > 0f)
            ProyectilJugador.DanioEnArea(punto, radioExplosion, danio);

        if (radioExplosion <= 0f && contraEnemigo)
        {
            IDaniable directo = golpeado != null ? golpeado.GetComponentInParent<IDaniable>() : null;
            if (directo != null)
                directo.RecibirDanio(danio);
        }

        if (contraEnemigo)
        {
            GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.impactoLaserEnemigo : null, punto, 0.75f);
            EfectosVisuales.Chispas(punto, EfectosVisuales.ColorChispa, cantidadChispasEnemigo, 14f);
            EfectosVisuales.Destello(punto, EfectosVisuales.ColorChispa, Mathf.Max(1.8f, radioExplosion * 0.5f), 0.1f);
        }
        else
        {
            GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.impactoLaserEscenario : null, punto, 0.5f);
            EfectosVisuales.Chispas(punto, EfectosVisuales.ColorMetal, cantidadChispasPared, 10f, 0.2f);
            EfectosVisuales.Destello(punto, EfectosVisuales.ColorMetal, 1.2f, 0.08f);
        }

        if (vfxImpactoPrefab != null)
        {
            Destroy(Instantiate(vfxImpactoPrefab, punto, Quaternion.identity), 3f);
        }

        Destroy(gameObject);
    }
}