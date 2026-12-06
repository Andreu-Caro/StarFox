using UnityEngine;
using UnityEngine.UI;

public class AlertaCriticaEscudo : MonoBehaviour
{
    [Header("Referencias")]
    public SistemaEscudoYVidas sistemaEscudo;
    public ParticleSystem humoParticulas;
    public Image imagenBordeRojo;
    public AudioSource audioAlerta;
    public AudioClip clipAlertaCritica;

    [Header("Umbral y ritmos")]
    public float umbralCritico = 25f;
    public float velocidadParpadeoBorde = 5f;
    [Range(0.05f, 1f)] public float alfaMaximoBorde = 0.7f;
    public Color colorBordeCritico = new Color(1f, 0.08f, 0.08f, 1f);

    [Header("Grosor del marco generado (0.05 a 0.45)")]
    [Range(0.05f, 0.45f)] public float grosorBorde = 0.18f;

    private bool enAlertaActiva = false;

    void Awake()
    {
        if (sistemaEscudo == null)
            sistemaEscudo = GetComponentInParent<SistemaEscudoYVidas>();
        if (sistemaEscudo == null)
            sistemaEscudo = FindFirstObjectByType<SistemaEscudoYVidas>();

        if (imagenBordeRojo != null && imagenBordeRojo.sprite == null)
        {
            imagenBordeRojo.sprite = CrearSpriteBordeDegradado(256, grosorBorde);
            imagenBordeRojo.type = Image.Type.Simple;
            imagenBordeRojo.raycastTarget = false;
        }

        if (audioAlerta != null)
        {
            audioAlerta.loop = true;
            audioAlerta.playOnAwake = false;
            if (clipAlertaCritica != null)
                audioAlerta.clip = clipAlertaCritica;
        }

        ApagarAlerta(limpiarHumo: true);
    }

    void Update()
    {
        if (sistemaEscudo == null) return;

        // Solo activa cuando la vida/escudo está en 25 o menos y la nave sigue viva
        bool debeAlertar = !sistemaEscudo.EstaDestruida
                           && sistemaEscudo.escudoActual <= umbralCritico
                           && sistemaEscudo.escudoActual > 0f;

        if (debeAlertar && !enAlertaActiva)
        {
            ActivarAlerta();
        }
        else if (!debeAlertar && enAlertaActiva)
        {
            ApagarAlerta(limpiarHumo: true);
        }

        if (enAlertaActiva)
        {
            ActualizarParpadeoBorde();
        }
    }

    private void ActivarAlerta()
    {
        enAlertaActiva = true;

        if (humoParticulas != null && !humoParticulas.isPlaying)
        {
            humoParticulas.gameObject.SetActive(true);
            humoParticulas.Play();
        }

        if (imagenBordeRojo != null)
        {
            imagenBordeRojo.gameObject.SetActive(true);
        }

        if (audioAlerta != null)
        {
            if (clipAlertaCritica != null && audioAlerta.clip != clipAlertaCritica)
                audioAlerta.clip = clipAlertaCritica;

            if (audioAlerta.clip != null && !audioAlerta.isPlaying)
                audioAlerta.Play();
        }
    }

    private void ApagarAlerta(bool limpiarHumo)
    {
        enAlertaActiva = false;

        if (humoParticulas != null)
        {
            humoParticulas.Stop(true, limpiarHumo
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting);
        }

        if (imagenBordeRojo != null)
        {
            Color c = colorBordeCritico;
            c.a = 0f;
            imagenBordeRojo.color = c;
            imagenBordeRojo.gameObject.SetActive(false);
        }

        if (audioAlerta != null && audioAlerta.isPlaying)
        {
            audioAlerta.Stop();
        }
    }

    private void ActualizarParpadeoBorde()
    {
        if (imagenBordeRojo == null) return;

        float pulso = (Mathf.Sin(Time.time * velocidadParpadeoBorde * Mathf.PI) + 1f) * 0.5f;
        Color c = colorBordeCritico;
        c.a = pulso * alfaMaximoBorde;
        imagenBordeRojo.color = c;
    }

    // Genera una textura con el centro transparente y un degradado opaco en los bordes
    private Sprite CrearSpriteBordeDegradado(int resolucion, float grosor)
    {
        Texture2D tex = new Texture2D(resolucion, resolucion, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < resolucion; y++)
        {
            float ny = (float)y / (resolucion - 1);
            float distY = Mathf.Min(ny, 1f - ny);

            for (int x = 0; x < resolucion; x++)
            {
                float nx = (float)x / (resolucion - 1);
                float distX = Mathf.Min(nx, 1f - nx);

                float distBorde = Mathf.Min(distX, distY);
                float alpha = 1f - Mathf.SmoothStep(0f, grosor, distBorde);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, resolucion, resolucion), new Vector2(0.5f, 0.5f));
    }

    void OnDisable()
    {
        ApagarAlerta(limpiarHumo: true);
    }
}