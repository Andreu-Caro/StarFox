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

    private Transform objetivo;
    private Vector3 direccionActual;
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
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        SphereCollider col = GetComponent<SphereCollider>();
        if (col == null)
            col = gameObject.AddComponent<SphereCollider>();

        col.isTrigger = true;
        col.radius = Mathf.Max(0.35f, col.radius);

        bool tieneVisual = GetComponentInChildren<Renderer>(true) != null || GetComponentInChildren<ParticleSystem>(true) != null;
        if (!tieneVisual)
        {
            GameObject nucleo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nucleo.name = "NucleoCargado";
            nucleo.transform.SetParent(transform, false);
            nucleo.transform.localScale = Vector3.one * 0.55f;
            Collider nucleoCol = nucleo.GetComponent<Collider>();
            if (nucleoCol != null) Destroy(nucleoCol);

            GameObject psGo = new GameObject("ParticulasBalaCargada");
            psGo.transform.SetParent(transform, false);
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.25f;
            main.startSpeed = 0f;
            main.startSize = 0.65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 40f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
        }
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
    }

    private void OnTriggerEnter(Collider other)
    {
        if (yaImpacto) return;
        if (other.GetComponentInParent<MoveShip>() != null) return;
        if (other.GetComponentInParent<ProyectilCargadoAutodirigido>() != null) return;

        if (other.GetComponentInParent<IDaniable>() != null ||
            other.CompareTag("Building") ||
            other.CompareTag("Obstacle") ||
            other.CompareTag("Enemy"))
        {
            Detonar(transform.position, other);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (yaImpacto) return;
        if (collision.transform.GetComponentInParent<MoveShip>() != null) return;
        if (collision.transform.GetComponentInParent<ProyectilCargadoAutodirigido>() != null) return;

        Vector3 punto = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        Detonar(punto, collision.collider);
    }

    private void Detonar(Vector3 punto, Collider golpeado)
    {
        yaImpacto = true;

        if (radioExplosion > 0f)
            ProyectilJugador.DanioEnArea(punto, radioExplosion, danio);

        IDaniable directo = golpeado != null ? golpeado.GetComponentInParent<IDaniable>() : null;
        if (directo != null)
            directo.RecibirDanio(danio);

        if (vfxImpactoPrefab != null)
        {
            Destroy(Instantiate(vfxImpactoPrefab, punto, Quaternion.identity), 3f);
        }
        else
        {
            EfectosVisuales.Destello(punto, EfectosVisuales.ColorEscudo, Mathf.Max(2f, radioExplosion * 0.7f), 0.14f);
        }

        Destroy(gameObject);
    }
}