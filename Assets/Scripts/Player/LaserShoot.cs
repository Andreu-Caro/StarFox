using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class LaserShoot : MonoBehaviour
{
    public GameObject blueLaserPrefab;
    public int blueLaserDamage = 10;

    public GameObject greenLaserPrefab;
    public int greenLaserDamage = 20;

    public GameObject redLaserPrefab;
    public int redLaserDamage = 30;

    public int currentLaserLevel = 1;

    public GameObject normalProjectilePrefab;
    public int normalDamage = 10;

    public Transform[] gunPoints; // GunLeft i GunRight
    public Transform aimPoint;    // L'esfera AimPoint

    public float projectileSpeed = 80f;
    public float fireCooldown = 0.15f;
    public float laserHitRadius = 0.8f;

    public GameObject bombPrefab;
    public GameObject bombExplosionVfxPrefab;
    public Transform bombSpawnPoint;
    public int currentBombs = 3;
    public int maxBombs = 5;
    public float bombSpeed = 25.0f;
    public float bombDetonationDistance = 40.0f;
    public float bombExplosionRadius = 12.0f;
    public int bombDamage = 100;
    public float bombCooldown = 1.0f;
    public float explosionLifetime = 3.0f;

    public AudioSource audioSource;
    public AudioClip normalLaserClip;
    public AudioClip bombLaunchClip;
    public AudioClip bombExplosionClip;

    public float normalVolume = 0.7f;
    public float bombVolume = 0.9f;
    public Vector2 pitchVariation = new Vector2(0.95f, 1.05f);


    private float nextFireTime = 0f;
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
        if (currentLaserLevel > 0)
        {
            ApplyLaserLevel(currentLaserLevel);
        }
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
        currentLaserLevel = 1;
        normalProjectilePrefab = defaultProjectilePrefab;
        projectileSpeed = defaultProjectileSpeed;
        normalDamage = defaultNormalDamage;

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

    public void UpgradeLaser(int levelsToAdd = 1)
    {
        if (levelsToAdd <= 0) return;

        currentLaserLevel = Mathf.Clamp(currentLaserLevel + levelsToAdd, 0, 3);
        ApplyLaserLevel(currentLaserLevel);
    }

    private void ApplyLaserLevel(int level)
    {
        switch (level)
        {
            case 1: // Azul
                if (blueLaserPrefab != null) normalProjectilePrefab = blueLaserPrefab;
                normalDamage = blueLaserDamage;
                fireCooldown = 0.15f;
                break;

            case 2: // Verde
                if (greenLaserPrefab != null) normalProjectilePrefab = greenLaserPrefab;
                normalDamage = greenLaserDamage;
                fireCooldown = 0.3f;
                break;

            case 3: // Rojo
                if (redLaserPrefab != null) normalProjectilePrefab = redLaserPrefab;
                normalDamage = redLaserDamage;
                fireCooldown = 0.5f;
                break;

            default:
                normalProjectilePrefab = defaultProjectilePrefab;
                normalDamage = defaultNormalDamage;
                fireCooldown = 0.15f;
                break;
        }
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

        if (Mouse.current.leftButton.isPressed && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireCooldown;
            ShootNormalLaser();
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

    void PlaySound(AudioClip clip, float volume, bool useRandomPitch)
    {
        if (audioSource == null || clip == null) return;

        audioSource.pitch = useRandomPitch ? Random.Range(pitchVariation.x, pitchVariation.y) : 1f;
        audioSource.PlayOneShot(clip, volume);
    }

    
}