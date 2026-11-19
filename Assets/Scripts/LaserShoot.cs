using UnityEngine;
using UnityEngine.InputSystem;

public class LaserShoot : MonoBehaviour
{
    public GameObject normalProjectilePrefab;
    public GameObject chargedProjectilePrefab;

    public Transform[] gunPoints; // GunLeft i GunRight
    public Transform aimPoint;    // L'esfera AimPoint

    public float projectileSpeed = 80f;
    public float chargedSpeed = 50f;

    public AudioSource audioSource;
    public AudioClip normalLaserClip;
    public AudioClip chargedLaserClip;
    public AudioClip chargeStartClip;
    public AudioClip chargeReadyClip;

    public float normalVolume = 0.7f;
    public float chargedVolume = 0.9f;
    public float chargeSoundVolume = 0.7f;
    public Vector2 pitchVariation = new Vector2(0.95f, 1.05f);

    public float holdTimer;
    public float chargeThreshold = 1.5f;

    private bool isCharging = false;
    private bool chargeReadyPlayed = false;

    void Update()
    {
        HandleShootingInput();
    }

    void HandleShootingInput()
    {
        if (Mouse.current == null) return;

        bool wasPressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool isPressing = Mouse.current.leftButton.isPressed;
        bool wasReleased = Mouse.current.leftButton.wasReleasedThisFrame;

        if (isPressing)
        {
            isCharging = true;
            chargeReadyPlayed = false;
            holdTimer = 0f;
            PlaySound(chargeStartClip, chargeSoundVolume, useRandomPitch: false);
        }

        if (isPressing && isCharging)
        {
            holdTimer += Time.deltaTime;

            if (!chargeReadyPlayed && holdTimer >= chargeThreshold)
            {
                chargeReadyPlayed = true;
                PlaySound(chargeReadyClip, chargeSoundVolume, useRandomPitch: false);
            }
        }

        if (wasReleased)
        {
            if (holdTimer >= chargeThreshold)
            {
                ShootChargedLaser();
            }
            else
            {
                ShootNormalLaser();
            }
            holdTimer = 0.0f;
            isCharging = false;
            chargeReadyPlayed = false;
        }
    }

    void ShootNormalLaser()
    {
        if (normalProjectilePrefab == null || gunPoints.Length == 0) return;

        PlaySound(normalLaserClip, normalVolume, useRandomPitch: true);

        foreach (Transform gunPoint in gunPoints)
        {
            Vector3 direction = (aimPoint != null) ? (aimPoint.position - gunPoint.position).normalized : gunPoint.forward;
            Quaternion rotation = Quaternion.LookRotation(direction);

            GameObject projectile = Instantiate(normalProjectilePrefab, gunPoint.position, rotation);

            Rigidbody rb = projectile.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = direction * projectileSpeed;
            }

            Destroy(projectile, 4.0f);
        }
    }

    void ShootChargedLaser()
    {
        GameObject prefabToUse = chargedProjectilePrefab != null ? chargedProjectilePrefab : normalProjectilePrefab;

        if (prefabToUse == null || gunPoints.Length == 0) return;

        PlaySound(chargedLaserClip, chargedVolume, useRandomPitch: true);

        foreach (Transform gunPoint in gunPoints)
        {
            Vector3 direction = (aimPoint != null) ? (aimPoint.position - gunPoint.position).normalized : gunPoint.forward;
            Quaternion rotation = Quaternion.LookRotation(direction);

            GameObject heavyProjectile = Instantiate(prefabToUse, gunPoint.position, rotation);

            Rigidbody rb = heavyProjectile.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = direction * chargedSpeed;
            }

            heavyProjectile.transform.localScale *= 1.5f; // Fem el tir carregat més gran

            Destroy(heavyProjectile, 5f);
        }
    }

    void PlaySound(AudioClip clip, float volume, bool useRandomPitch)
    {
        if (audioSource == null || clip == null) return;

        audioSource.pitch = useRandomPitch ? Random.Range(pitchVariation.x, pitchVariation.y) : 1f;
        audioSource.PlayOneShot(clip, volume);
    }
}