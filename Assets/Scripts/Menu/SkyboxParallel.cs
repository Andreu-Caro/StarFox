using UnityEngine;

public class SkyboxParallel : MonoBehaviour
{
    public float velocidad = 2.0f;

    // Update is called once per frame
    void Update()
    {
        if (RenderSettings.skybox != null)
        {
            float rotacion = Mathf.Repeat(Time.time * velocidad, 360f);
            RenderSettings.skybox.SetFloat("_Rotation", rotacion);
        }
    }
}
