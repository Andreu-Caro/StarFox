using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShipHUD : MonoBehaviour
{
    public ShipHealthController shipHealth;
    public LaserShoot laserShoot;

    public Image shieldBarImage;
    public Color fullShieldColor;
    public Color midShieldColor = Color.yellow;
    public Color lowShieldColor = Color.red;
    public float midThreshold = 0.75f;
    public float lowThreshold = 0.25f;

    public TMP_Text livesText;
    public TMP_Text bombsText;

    void Start()
    {
        if (shipHealth == null)
            shipHealth = FindFirstObjectByType<ShipHealthController>();

        if (laserShoot == null)
            laserShoot = FindFirstObjectByType<LaserShoot>();
    }

    void Update()
    {
        if (shipHealth != null)
        {
            float ratio = shipHealth.maxShield > 0
                ? Mathf.Clamp01((float)shipHealth.currentShield / shipHealth.maxShield)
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
                livesText.text = $"x{shipHealth.currentLives}";
        }

        if (laserShoot != null && bombsText != null)
        {
            bombsText.text = $"x{laserShoot.currentBombs}";
        }
    }
}