using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShipHUD : MonoBehaviour
{
    public SistemaEscudoYVidas sistemaEscudoYVidas;
    public LaserShoot laserShoot;

    public Image shieldBarImage;
    public Color fullShieldColor = Color.blue;
    public Color midShieldColor = Color.yellow;
    public Color lowShieldColor = Color.red;
    public float midThreshold = 0.75f;
    public float lowThreshold = 0.25f;

    public TMP_Text livesText;
    public TMP_Text bombsText;

    void Start()
    {
        if (sistemaEscudoYVidas == null)
            sistemaEscudoYVidas = FindFirstObjectByType<SistemaEscudoYVidas>();

        if (laserShoot == null)
            laserShoot = FindFirstObjectByType<LaserShoot>();
    }

    void Update()
    {
        if (sistemaEscudoYVidas != null)
        {
            float ratio = sistemaEscudoYVidas.escudoMaximo > 0
                ? Mathf.Clamp01((float)sistemaEscudoYVidas.escudoActual / sistemaEscudoYVidas.escudoMaximo)
                : 0f;

            if (shieldBarImage != null)
            {
                shieldBarImage.fillAmount = ratio;

                if (ratio > midThreshold)
                {
                    float t = Mathf.InverseLerp(midThreshold, 1f, ratio);
                    shieldBarImage.color = Color.Lerp(midShieldColor, fullShieldColor, t);
                }
                else if (ratio > lowThreshold)
                {
                    float t = Mathf.InverseLerp(lowThreshold, midThreshold, ratio);
                    shieldBarImage.color = Color.Lerp(lowShieldColor, midShieldColor, t);
                }
                else
                {
                    shieldBarImage.color = lowShieldColor;
                }
            }

            if (livesText != null)
                livesText.text = $"x {sistemaEscudoYVidas.vidasActuales}";
        }

        if (laserShoot != null && bombsText != null)
        {
            bombsText.text = $"x {laserShoot.currentBombs}";
        }
    }
}