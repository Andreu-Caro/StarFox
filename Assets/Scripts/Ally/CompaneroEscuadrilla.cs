using System.Collections;
using UnityEngine;

// Vuelo de un compañero de escuadrilla. Lo crea y configura Escuadrilla al empezar el nivel;
// no hace falta añadirlo a mano.
public class CompaneroEscuadrilla : MonoBehaviour
{
    private enum Modo { Formacion, Rescate, Retirada, Celebracion }

    public Escuadrilla.DatosCompanero Datos { get; private set; }
    public bool EnFormacion => modo == Modo.Formacion;
    public Vector3 DestinoRescate { get; set; }

    private Escuadrilla esc;
    private Transform pivote;
    private Modo modo = Modo.Formacion;

    private bool colocado;
    private Vector3 offsetActual;
    private float relZ, velRelZ;
    private float velX, velY;
    private float fase;
    private Vector3 posAnterior;
    private float rollExtra;
    private bool rodando;
    private float proximoDisparo;
    private float proximoTonel;
    private float ultimaQueja = -100f;
    private float velocidadSalida;
    private float sacudida;

    public void Configurar(Escuadrilla e, Escuadrilla.DatosCompanero d, Transform piv, int indice)
    {
        esc = e;
        Datos = d;
        pivote = piv;
        fase = indice * 2.1f + Random.Range(0f, 1f);
        offsetActual = d.posicionFormacion;
        proximoDisparo = Time.time + Random.Range(2f, 4f) + indice;
        proximoTonel = Time.time + Random.Range(12f, 25f);
    }

    void Update()
    {
        if (esc == null || esc.Jugador == null) return;

        Transform jugador = esc.Jugador;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Primera vez: aparece detrás de la cámara (o directamente en su sitio) y adelanta a la nave
        if (!colocado)
        {
            colocado = true;
            float atras = esc.entradaDesdeAtras ? -28f - fase * 2f : Datos.posicionFormacion.z;
            transform.position = jugador.position + new Vector3(Datos.posicionFormacion.x, Datos.posicionFormacion.y, atras);
            relZ = atras;
            posAnterior = transform.position;

            // Borra el rastro de la estela desde el origen hasta su posición inicial
            foreach (TrailRenderer tr in GetComponentsInChildren<TrailRenderer>()) tr.Clear();
        }

        switch (modo)
        {
            case Modo.Formacion:
            case Modo.Rescate:
                VolarSiguiendo(jugador, dt);
                break;
            case Modo.Retirada:
            case Modo.Celebracion:
                VolarHuyendo(dt);
                break;
        }

        Inclinar(dt);

        if (modo == Modo.Formacion)
        {
            IntentarDisparar();
            if (esc.tonelesAleatorios && !esc.EnBoss && Time.time >= proximoTonel)
            {
                proximoTonel = Time.time + Random.Range(15f, 30f);
                Tonel();
            }
        }
    }

    // ---------------------------------------------------------------- Movimiento

    private void VolarSiguiendo(Transform jugador, float dt)
    {
        Vector3 objetivo;
        MoveShip nave = esc.Nave;

        if (modo == Modo.Rescate)
        {
            objetivo = DestinoRescate;
        }
        else
        {
            Vector3 offsetObjetivo = esc.EnBoss ? Datos.posicionBoss : Datos.posicionFormacion;
            offsetActual = Vector3.Lerp(offsetActual, offsetObjetivo, dt * 1.2f);

            float t = Time.time;
            float a = esc.amplitudBalanceo;
            Vector3 balanceo = new Vector3(
                Mathf.Sin(t * 0.7f + fase) * a,
                Mathf.Sin(t * 1.1f + fase * 1.3f) * a * 0.6f,
                Mathf.Sin(t * 0.45f + fase * 0.7f) * a * 1.5f);

            // Si la nave está cayendo (muerte), siguen recto sin bajar con ella
            Vector3 basePos = jugador.position;
            if (nave != null && nave.IsFallingOnDeath)
                basePos = new Vector3(transform.position.x - offsetActual.x, transform.position.y - offsetActual.y, jugador.position.z);

            objetivo = basePos + offsetActual + balanceo;
        }

        objetivo.x = Mathf.Clamp(objetivo.x, -esc.limiteX, esc.limiteX);
        objetivo.y = Mathf.Clamp(EsquivarEdificios(objetivo), esc.alturaMinima, esc.alturaMaxima);

        Vector3 pos = transform.position;
        float suav = modo == Modo.Rescate ? esc.suavizado * 0.6f : esc.suavizado;

        // X e Y se suavizan en coordenadas del mundo (siguen a la nave con retraso natural);
        // Z se suaviza respecto a la nave para no quedarse atrás mientras el raíl avanza.
        pos.x = Mathf.SmoothDamp(pos.x, objetivo.x, ref velX, suav);
        pos.y = Mathf.SmoothDamp(pos.y, objetivo.y, ref velY, suav);
        relZ = Mathf.SmoothDamp(relZ, objetivo.z - jugador.position.z, ref velRelZ, modo == Modo.Rescate ? 0.7f : suav * 1.6f);
        pos.z = jugador.position.z + relZ;

        posAnterior = transform.position;
        transform.position = pos;
    }

    // Si hay un edificio delante, sube por encima de él
    private float EsquivarEdificios(Vector3 objetivo)
    {
        Vector3 origen = new Vector3(objetivo.x, transform.position.y, transform.position.z);
        RaycastHit[] hits = Physics.SphereCastAll(origen, 1.5f, Vector3.forward, esc.distanciaEsquivar, ~0, QueryTriggerInteraction.Ignore);

        float y = objetivo.y;
        foreach (RaycastHit h in hits)
        {
            if (h.collider == null) continue;
            if (h.collider.GetComponentInParent<MoveShip>() != null) continue;
            if (h.collider.GetComponentInParent<IDaniable>() != null) continue;
            if (h.collider.GetComponentInParent<BossFinal>() != null) continue;

            float techo = h.collider.bounds.max.y + esc.margenSobreEdificios;
            if (techo > esc.alturaMaxima) continue;   // Muros invisibles o montañas: no intenta pasar por encima
            if (techo > y) y = techo;
        }
        return y;
    }

    private void VolarHuyendo(float dt)
    {
        velocidadSalida += dt * 30f;
        Vector3 dir = modo == Modo.Retirada ? new Vector3(0.25f * Mathf.Sign(transform.position.x + 0.01f), 0.55f, 1f)
                                            : new Vector3(0f, 0.35f, 1f);
        posAnterior = transform.position;
        transform.position += dir.normalized * (25f + velocidadSalida) * dt;

        // Humo mientras se retira tocado
        if (modo == Modo.Retirada && Random.value < dt * 12f)
            EfectosVisuales.Chispas(transform.position, new Color(0.35f, 0.35f, 0.35f), 3, 3f, 0.6f, 0.6f);
    }

    private void Inclinar(float dt)
    {
        if (pivote == null) return;

        Vector3 vel = (transform.position - posAnterior) / dt;
        float roll = Mathf.Clamp(-velX * 3f, -esc.inclinacionMaxima, esc.inclinacionMaxima);
        float pitch = Mathf.Clamp(-velY * 2f, -20f, 20f);
        if (modo == Modo.Retirada || modo == Modo.Celebracion)
            pitch = Mathf.Clamp(-vel.y * 0.8f, -30f, 0f);

        // Pequeña sacudida al recibir un impacto
        if (sacudida > 0f)
        {
            sacudida = Mathf.Max(0f, sacudida - dt * 3f);
            roll += Mathf.Sin(Time.time * 60f) * 25f * sacudida;
        }

        Quaternion objetivo = Quaternion.Euler(pitch, 0f, roll + rollExtra);
        pivote.localRotation = rodando ? objetivo : Quaternion.Slerp(pivote.localRotation, objetivo, dt * 8f);
    }

    // ---------------------------------------------------------------- Disparo de apoyo

    private void IntentarDisparar()
    {
        if (!esc.disparar || Time.time < proximoDisparo) return;
        if (esc.Nave != null && esc.Nave.IsFallingOnDeath) return;

        proximoDisparo = Time.time + Random.Range(esc.cadenciaDisparo.x, esc.cadenciaDisparo.y);

        Transform objetivo = esc.BuscarObjetivo(transform.position);
        if (objetivo == null) return;

        bool acierta = Random.value < esc.punteria;
        bool esBoss = esc.EnBoss;
        int danio = esc.danioDisparo;
        Vector3 origen = transform.position + transform.forward * 1.5f;

        esc.LanzarLaser(origen, objetivo, acierta, esc.colorLaser, p =>
        {
            EfectosVisuales.Chispas(p, esc != null ? esc.colorLaser : Color.green, 6, 10f, 0.2f, 0.25f);
            if (!esBoss) Escuadrilla.DanioSinRematar(objetivo, danio);   // Al boss no le hacen daño
        });
        esc.SonarDisparo(transform.position);
    }

    // ---------------------------------------------------------------- Fuego amigo

    void OnTriggerEnter(Collider other)
    {
        if (modo == Modo.Retirada || modo == Modo.Celebracion) return;

        ProyectilJugador laser = other.GetComponentInParent<ProyectilJugador>();
        ProyectilCargadoAutodirigido cargado = other.GetComponentInParent<ProyectilCargadoAutodirigido>();
        if (laser == null && cargado == null) return;

        Vector3 punto = other.transform.position;
        EfectosVisuales.Chispas(punto, EfectosVisuales.ColorChispa, 8, 10f, 0.2f, 0.25f);
        sacudida = 1f;

        // El láser normal atraviesa los triggers: lo eliminamos para que se note el impacto
        if (laser != null) Destroy(laser.gameObject);

        if (Time.time - ultimaQueja >= esc.esperaQueja)
        {
            ultimaQueja = Time.time;
            GestorAudio.Sonar(GestorAudio.Instancia != null ? GestorAudio.Instancia.golpeEnemigo : null, transform.position, 0.5f);
            SistemaDialogos.Decir(Datos.nombre, Datos.quejaFuegoAmigo, 1f);
        }
    }

    // ---------------------------------------------------------------- Acciones (las llama Escuadrilla)

    public void RecibirImpactoVisual(Vector3 punto)
    {
        EfectosVisuales.Chispas(punto, EfectosVisuales.ColorChispa, 6, 8f, 0.2f, 0.25f);
        sacudida = Mathf.Max(sacudida, 0.6f);
    }

    public void Tonel()
    {
        if (!rodando) StartCoroutine(RutinaTonel());
    }

    private IEnumerator RutinaTonel()
    {
        rodando = true;
        float dur = 0.6f;
        float sentido = Random.value < 0.5f ? 1f : -1f;
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float k = t / dur;
            rollExtra = sentido * 360f * (k * k * (3f - 2f * k));
            yield return null;
        }
        rollExtra = 0f;
        rodando = false;
    }

    public void VolverAFormacion()
    {
        if (modo == Modo.Rescate) modo = Modo.Formacion;
    }

    public void EmpezarRescate()
    {
        if (modo == Modo.Formacion) modo = Modo.Rescate;
    }

    public void Retirarse()
    {
        modo = Modo.Retirada;
        EfectosVisuales.Explosion(transform.position, 0.4f);
        velocidadSalida = 0f;
        Destroy(gameObject, 5f);
    }

    public void Celebrar(float retraso)
    {
        if (modo == Modo.Retirada) return;
        StartCoroutine(RutinaCelebrar(retraso));
    }

    private IEnumerator RutinaCelebrar(float retraso)
    {
        yield return new WaitForSeconds(retraso);
        Tonel();
        yield return new WaitForSeconds(0.7f);
        modo = Modo.Celebracion;
        velocidadSalida = 0f;
        Destroy(gameObject, 6f);
    }
}
