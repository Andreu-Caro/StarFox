using System.Collections.Generic;
using UnityEngine;

// Sombra de la nave sobre el suelo, como en Star Fox 64: ayuda a saber a qué altura vuelas.
//
// MONTAJE: añadir este componente a la nave (Ship 1) y arrastrar el shader
// Shaders/SombraNave a "Shader Sombra". También funciona si se pone en otro objeto (busca la nave).
//
// - Silueta: aplana las mallas de la nave sobre el suelo (tiene la forma de la nave y se inclina con ella).
// - Mancha: una mancha ovalada difuminada (más simple y suave).
// En los dos casos la sombra se aclara y se agranda cuanto más alto vuelas.
// También pueden tener sombra los compañeros de escuadrilla.
public class SombraNave : MonoBehaviour
{
    public enum Tipo { Silueta, Mancha }

    [Header("Aspecto")]
    public Tipo tipo = Tipo.Silueta;
    [Tooltip("Arrastra aquí Shaders/SombraNave. Si falta, se busca por nombre y si no se usa uno estándar.")]
    public Shader shaderSombra;
    public Color colorSombra = new Color(0f, 0f, 0.05f, 0.55f);
    [Range(0f, 1f)] public float opacidadMinima = 0.12f;   // Opacidad cuando vuelas a la altura máxima
    public float alturaDesvanecer = 30f;                    // A esta altura sobre el suelo la sombra es la más clara
    public float tamanoMancha = 4f;                         // Solo en modo Mancha
    [Range(1f, 2f)] public float crecimientoConAltura = 1.4f;

    [Header("Suelo")]
    public float distanciaRayo = 120f;
    [Tooltip("Si no hay ningún collider debajo (p. ej. agua sin collider), usa esta altura como suelo.")]
    public bool usarAlturaFija = true;
    public float alturaFija = 0f;
    public float separacionSuelo = 0.05f;

    [Header("Compañeros")]
    public bool sombraCompaneros = true;

    private class Sombreado
    {
        public Transform raiz;
        public readonly List<MeshFilter> mallas = new List<MeshFilter>();
        public readonly List<Renderer> renders = new List<Renderer>();
        public Transform mancha;
        public MeshRenderer renderMancha;
    }

    private readonly List<Sombreado> objetos = new List<Sombreado>();
    private MoveShip nave;
    private Material matSilueta;
    private Material matMancha;
    private Mesh quad;
    private bool preparado;
    private float proximaBusqueda;
    private static readonly int idColor = Shader.PropertyToID("_Color");
    private static readonly int idBaseColor = Shader.PropertyToID("_BaseColor");

    void Start()
    {
        nave = GetComponentInParent<MoveShip>();          // Normalmente está en la propia nave
        if (nave == null) nave = FindFirstObjectByType<MoveShip>();
        if (nave == null) { enabled = false; return; }

        Shader s = shaderSombra != null ? shaderSombra : Shader.Find("Custom/SombraNave");
        if (s == null) s = Shader.Find("Sprites/Default");

        matSilueta = new Material(s) { name = "SombraSilueta" };
        matMancha = new Material(s) { name = "SombraMancha", mainTexture = CrearTexturaMancha() };
        quad = CrearQuad();
    }

    // Se prepara en el primer LateUpdate, cuando la nave ya ha creado su motor
    private void Preparar()
    {
        preparado = true;

        Sombreado jugador = new Sombreado { raiz = nave.transform };
        List<Transform> excluir = new List<Transform>();
        if (nave.barrelRollEffectObject != null) excluir.Add(nave.barrelRollEffectObject.transform);
        if (nave.engineThrusterObject != null && nave.engineThrusterObject.scene.IsValid())
            excluir.Add(nave.engineThrusterObject.transform);
        RecogerMallas(jugador, nave.transform, excluir);
        objetos.Add(jugador);
    }

    private void RecogerMallas(Sombreado o, Transform raiz, List<Transform> excluir)
    {
        foreach (MeshFilter mf in raiz.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            Renderer r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled || !mf.gameObject.activeInHierarchy) continue;

            bool fuera = false;
            foreach (Transform ex in excluir)
                if (mf.transform.IsChildOf(ex)) { fuera = true; break; }
            if (fuera) continue;

            o.mallas.Add(mf);
            o.renders.Add(r);
        }
    }

    // Busca de vez en cuando compañeros nuevos (los crea Escuadrilla al empezar)
    private void BuscarCompaneros()
    {
        proximaBusqueda = Time.time + 1f;
        foreach (CompaneroEscuadrilla c in FindObjectsByType<CompaneroEscuadrilla>(FindObjectsSortMode.None))
        {
            bool yaEsta = false;
            foreach (Sombreado o in objetos)
                if (o.raiz == c.transform) { yaEsta = true; break; }
            if (yaEsta) continue;

            Sombreado nuevo = new Sombreado { raiz = c.transform };
            RecogerMallas(nuevo, c.transform, new List<Transform>());
            objetos.Add(nuevo);
        }
    }

    void LateUpdate()
    {
        if (nave == null) return;
        if (!preparado) Preparar();
        if (sombraCompaneros && Time.time >= proximaBusqueda) BuscarCompaneros();

        for (int i = objetos.Count - 1; i >= 0; i--)
        {
            Sombreado o = objetos[i];
            if (o.raiz == null)
            {
                if (o.mancha != null) Destroy(o.mancha.gameObject);
                objetos.RemoveAt(i);
                continue;
            }

            bool visible = o.raiz.gameObject.activeInHierarchy;
            if (o.raiz == nave.transform && nave.CaidaCompletada) visible = false;

            if (!visible || !BuscarSuelo(o.raiz, out Vector3 punto, out Vector3 normal))
            {
                if (o.renderMancha != null) o.renderMancha.enabled = false;
                continue;
            }

            float altura = Mathf.Max(0f, o.raiz.position.y - punto.y);
            float k = Mathf.Clamp01(altura / Mathf.Max(0.01f, alturaDesvanecer));
            Color c = colorSombra;
            c.a = Mathf.Lerp(colorSombra.a, opacidadMinima, k);

            if (tipo == Tipo.Silueta)
            {
                if (o.renderMancha != null) o.renderMancha.enabled = false;
                DibujarSilueta(o, punto.y + separacionSuelo, c, Mathf.Lerp(1f, crecimientoConAltura, k * 0.5f));
            }
            else
            {
                ColocarMancha(o, punto, normal, c, Mathf.Lerp(1f, crecimientoConAltura, k));
            }
        }
    }

    private bool BuscarSuelo(Transform objeto, out Vector3 punto, out Vector3 normal)
    {
        Vector3 origen = objeto.position + Vector3.up * 0.5f;
        RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.down, distanciaRayo, ~0, QueryTriggerInteraction.Ignore);

        float mejor = float.MaxValue;
        punto = Vector3.zero;
        normal = Vector3.up;
        bool hay = false;

        foreach (RaycastHit h in hits)
        {
            if (h.collider == null || h.distance >= mejor) continue;
            if (h.collider.transform.IsChildOf(objeto)) continue;
            if (h.collider.GetComponentInParent<MoveShip>() != null) continue;

            mejor = h.distance;
            punto = h.point;
            normal = h.normal;
            hay = true;
        }

        if (!hay && usarAlturaFija && objeto.position.y > alturaFija)
        {
            punto = new Vector3(objeto.position.x, alturaFija, objeto.position.z);
            normal = Vector3.up;
            hay = true;
        }
        return hay;
    }

    // Aplana cada malla sobre el plano horizontal del suelo (luz vertical, como en el original)
    private void DibujarSilueta(Sombreado o, float ySuelo, Color c, float escala)
    {
        matSilueta.SetColor(idColor, c);
        matSilueta.SetColor(idBaseColor, c);

        Vector3 centro = o.raiz.position;
        Matrix4x4 aplanar =
            Matrix4x4.TRS(new Vector3(centro.x, ySuelo, centro.z), Quaternion.identity, new Vector3(escala, 0.001f, escala)) *
            Matrix4x4.Translate(new Vector3(-centro.x, -centro.y, -centro.z));

        for (int i = 0; i < o.mallas.Count; i++)
        {
            MeshFilter mf = o.mallas[i];
            Renderer r = o.renders[i];
            if (mf == null || r == null || !r.enabled || !mf.gameObject.activeInHierarchy) continue;

            Matrix4x4 m = aplanar * mf.transform.localToWorldMatrix;
            Mesh malla = mf.sharedMesh;
            for (int sub = 0; sub < malla.subMeshCount; sub++)
                Graphics.DrawMesh(malla, m, matSilueta, 0, null, sub, null, false, false);
        }
    }

    private void ColocarMancha(Sombreado o, Vector3 punto, Vector3 normal, Color c, float escala)
    {
        if (o.mancha == null)
        {
            GameObject go = new GameObject("Sombra_" + o.raiz.name);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            o.renderMancha = go.AddComponent<MeshRenderer>();
            o.renderMancha.sharedMaterial = matMancha;
            o.renderMancha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            o.renderMancha.receiveShadows = false;
            o.mancha = go.transform;
        }

        o.renderMancha.enabled = true;
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        mpb.SetColor(idColor, c);
        mpb.SetColor(idBaseColor, c);
        o.renderMancha.SetPropertyBlock(mpb);

        float giro = o.raiz.eulerAngles.y;
        o.mancha.position = punto + normal * separacionSuelo;
        o.mancha.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, giro, 0f);

        // Más ancha que larga, como una nave con alas; se estrecha al inclinarse
        float alabeo = Mathf.Abs(Mathf.Cos(o.raiz.eulerAngles.z * Mathf.Deg2Rad));
        float t = tamanoMancha * escala;
        o.mancha.localScale = new Vector3(t * 1.4f * Mathf.Lerp(0.45f, 1f, alabeo), 1f, t);
    }

    // ---------------------------------------------------------------- Recursos generados en código

    private static Texture2D CrearTexturaMancha()
    {
        const int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 1f - Mathf.SmoothStep(0.35f, 1f, d);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Mesh CrearQuad()
    {
        Mesh m = new Mesh { name = "QuadSombra" };
        m.vertices = new[]
        {
            new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
            new Vector3(-0.5f, 0f, 0.5f),  new Vector3(0.5f, 0f, 0.5f)
        };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    void OnDestroy()
    {
        if (matSilueta != null) Destroy(matSilueta);
        if (matMancha != null) Destroy(matMancha);
        if (quad != null) Destroy(quad);
    }
}
