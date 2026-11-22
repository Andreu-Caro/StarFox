using System.Collections;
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
    public int normalDamage;
    public int chargedDamage;
    public float laserHitRadius;

    public GameObject bombPrefab;
    public GameObject bombExplosionVfxPrefab;
    public Transform bombSpawnPoint;
    public int currentBombs;
    public int maxBombs;
    public float bombSpeed;
    public float bombDetonationDistance;
    public float bombExplosionRadius;
    public int bombDamage;
    public float bombCooldown;
    public float explosionLifetime;

    public AudioSource audioSource;
    public AudioClip normalLaserClip;
    public AudioClip chargedLaserClip;
    public AudioClip chargeStartClip;
    public AudioClip chargeReadyClip;
    public AudioClip bombLaunchClip;
    public AudioClip bombExplosionClip;

    public float normalVolume = 0.7f;
    public float chargedVolume = 0.9f;
    public float chargeSoundVolume = 0.7f;
    public float bombVolume = 0.9f;
    public Vector2 pitchVariation = new Vector2(0.95f, 1.05f);

    public float holdTimer;
    public float chargeThreshold = 1.5f;

    private bool isCharging = false;
    private bool chargeReadyPlayed = false;
    private float nextBombTime = 0f;

    // Estado inicial para reiniciar mejoras al morir
    private GameObject defaultProjectilePrefab;
    private float defaultProjectileSpeed;
    private int defaultNormalDamage;
    private bool[] defaultGunPointsActive;

    void Start()
    {
        currentBombs = Mathf.Clamp(currentBombs, 0, maxBombs);
        GuardarEstadoInicialLaser();
    }

    void Update()
    {
        HandleShootingInput();
        HandleBombInput();
    }

    private void GuardarEstadoInicialLaser()
    {
        defaultProjectilePrefab = normalProjectilePrefab;
        defaultProjectileSpeed = projectileSpeed;
        defaultNormalDamage = normalDamage;

        if (gunPoints != null)
        {
            defaultGunPointsActive = new bool[gunPoints.Length];
            for (int i = 0; i < gunPoints.Length; i++)
            {
                if (gunPoints[i] != null)
                    defaultGunPointsActive[i] = gunPoints[i].gameObject.activeSelf;
            }
        }
    }

    public void ResetUpgrades()
    {
        normalProjectilePrefab = defaultProjectilePrefab;
        projectileSpeed = defaultProjectileSpeed;
        normalDamage = defaultNormalDamage;
        holdTimer = 0f;
        isCharging = false;
        chargeReadyPlayed = false;

        if (gunPoints != null && defaultGunPointsActive != null)
        {
            for (int i = 0; i < gunPoints.Length; i++)
            {
                if (gunPoints[i] != null && i < defaultGunPointsActive.Length)
                    gunPoints[i].gameObject.SetActive(defaultGunPointsActive[i]);
            }
        }
    }

    public void AddBombs(int amount)
    {
        if (amount <= 0) return;
        currentBombs = Mathf.Clamp(currentBombs + amount, 0, maxBombs);
    }

    void HandleBombInput()
    {
        if (Mouse.current == null) return;

        if (Mouse.current.rightButton.wasPressedThisFrame && Time.time >= nextBombTime && currentBombs > 0)
        {
            currentBombs--;
            nextBombTime = Time.time + bombCooldown;
            LaunchBomb();
        }
    }

    void LaunchBomb()
    {
        if (bombPrefab == null) return;

        Transform origin = bombSpawnPoint != null ? bombSpawnPoint : transform;
        Vector3 direction = (aimPoint != null) ? (aimPoint.position - origin.position).normalized : origin.forward.normalized;

        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;

        Quaternion rotation = Quaternion.LookRotation(direction);
        GameObject bomb = Instantiate(bombPrefab, origin.position, rotation);

        Rigidbody bombRb = bomb.GetComponent<Rigidbody>();
        if (bombRb != null)
        {
            bombRb.useGravity = false;
            bombRb.isKinematic = true;
        }

        PlaySound(bombLaunchClip, bombVolume, useRandomPitch: false);
        StartCoroutine(BombFlightRoutine(bomb, origin.position, direction));
    }

    private IEnumerator BombFlightRoutine(GameObject bomb, Vector3 startPos, Vector3 direction)
    {
        while (bomb != null)
        {
            float step = bombSpeed * Time.deltaTime;
            bomb.transform.position += direction * step;

            if (Vector3.Distance(startPos, bomb.transform.position) >= bombDetonationDistance)
            {
                DetonateBomb(bomb.transform.position);
                Destroy(bomb);
                yield break;
            }

            yield return null;
        }
    }

    public void DetonateBomb(Vector3 explosionPos)
    {
        if (bombExplosionVfxPrefab != null)
        {
            GameObject explosion = Instantiate(bombExplosionVfxPrefab, explosionPos, Quaternion.identity);
            Destroy(explosion, explosionLifetime);
        }

        PlaySound(bombExplosionClip, bombVolume, useRandomPitch: true);
    }

    void HandleShootingInput()
    {
        if (Mouse.current == null) return;

        bool wasPressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool isPressing = Mouse.current.leftButton.isPressed;
        bool wasReleased = Mouse.current.leftButton.wasReleasedThisFrame;

        if (wasPressed)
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
            if (!gunPoint.gameObject.activeInHierarchy) continue;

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
            if (!gunPoint.gameObject.activeInHierarchy) continue;

            Vector3 direction = (aimPoint != null) ? (aimPoint.position - gunPoint.position).normalized : gunPoint.forward;
            Quaternion rotation = Quaternion.LookRotation(direction);

            GameObject heavyProjectile = Instantiate(prefabToUse, gunPoint.position, rotation);

            Rigidbody rb = heavyProjectile.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = direction * chargedSpeed;
            }

            heavyProjectile.transform.localScale *= 1.5f;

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