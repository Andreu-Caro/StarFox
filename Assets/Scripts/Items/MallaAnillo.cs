using UnityEngine;

// Genera por código una malla de toro (aro) para el Supply Ring.
// El aro queda en el plano XY, es decir, la nave lo atraviesa volando en Z.
// Podéis sustituirlo por un modelo propio (MagicaVoxel/Blender) cuando lo tengáis.
[RequireComponent(typeof(MeshFilter))]
[ExecuteAlways]
public class MallaAnillo : MonoBehaviour
{
    public float radioMayor = 1.2f;   // Radio del aro
    public float radioMenor = 0.15f;  // Grosor del aro
    [Range(8, 96)] public int segmentos = 48;
    [Range(4, 32)] public int lados = 12;

    void OnEnable()
    {
        Generar();
    }

    void OnValidate()
    {
        Generar();
    }

    public void Generar()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null) return;

        Mesh mesh = new Mesh();
        mesh.name = "AnilloProcedural";

        int nVert = (segmentos + 1) * (lados + 1);
        Vector3[] vertices = new Vector3[nVert];
        Vector3[] normales = new Vector3[nVert];
        Vector2[] uvs = new Vector2[nVert];
        int[] triangulos = new int[segmentos * lados * 6];

        int v = 0;
        for (int i = 0; i <= segmentos; i++)
        {
            float a = (float)i / segmentos * Mathf.PI * 2f;
            Vector3 centro = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radioMayor;

            for (int j = 0; j <= lados; j++)
            {
                float b = (float)j / lados * Mathf.PI * 2f;
                Vector3 normal = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b));

                vertices[v] = centro + normal * radioMenor;
                normales[v] = normal;
                uvs[v] = new Vector2((float)i / segmentos, (float)j / lados);
                v++;
            }
        }

        int t = 0;
        for (int i = 0; i < segmentos; i++)
        {
            for (int j = 0; j < lados; j++)
            {
                int a0 = i * (lados + 1) + j;
                int a1 = a0 + 1;
                int b0 = (i + 1) * (lados + 1) + j;
                int b1 = b0 + 1;

                triangulos[t++] = a0; triangulos[t++] = b0; triangulos[t++] = a1;
                triangulos[t++] = a1; triangulos[t++] = b0; triangulos[t++] = b1;
            }
        }

        mesh.vertices = vertices;
        mesh.normals = normales;
        mesh.uv = uvs;
        mesh.triangles = triangulos;
        mesh.RecalculateBounds();

        mf.sharedMesh = mesh;
    }
}
