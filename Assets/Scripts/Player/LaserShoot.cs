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

    [Header("Impacto de proyectiles (añadido por AG)")]
    public float chargedExplosionRadius = 4f;   // Daño en área del disparo cargado
    public GameObject laserImpactVfxPrefab;     // Opcional: chispa al impactar
    public float bombContactRadius = 2f;        // La bomba explota antes si toca a un enemigo

    [Header("Laser Upgrade (añadido por AG)")]
    public int maxLaserLevel = 2;                       // 0 = base, 1 = mejora, 2 = hyper
    public float damageMultiplierPerLevel = 1f;         // +100% de daño por nivel
    public float projectileScalePerLevel = 0.35f;       // El láser se ve más gordo con cada nivel
    public GameObject[] upgradedProjectilePrefabs;      // Opcional: [0] prefab nivel 1, [1] prefab nivel 2 (otro color)
    public AudioClip upgradeClip;
    public int LaserLevel { get; private set; } = 0;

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
        // En el prefab Ship estos valores estaban a 0: sin daño los enemigos no mueren
        // y con maxBombs = 0 no se pueden tener bombas. Ponemos valores por defecto razonables.
        if (normalDamage <= 0) { normalDamage = 10; Debug.LogWarning("LaserShoot: normalDamage era 0, se usa 10. Ajustadlo en el Inspector."); }
        if (chargedDamage <= 0) { chargedDamage = 40; Debug.LogWarning("LaserShoot: chargedDamage era 0, se usa 40."); }
        if (maxBombs <= 0) { maxBombs = 9; currentBombs = Mathf.Max(currentBombs, 3); Debug.LogWarning("LaserShoot: maxBombs era 0, se usa 9 (empezando con 3)."); }
        if (bombDamage <= 0) { bombDamage = 60; Debug.LogWarning("LaserShoot: bombDamage era 0, se usa 60."); }
        if (bombExplosionRadius <= 0f) bombExplosionRadius = 12f;
        if (bombSpeed <= 0f) bombSpeed = 60f;
        if (bombDetonationDistance <= 0f) bombDetonationDistance = 60f;
        if (explosionLifetime <= 0f) explosionLifetime = 3f;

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
        LaserLevel = 0;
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

    // Lo llama el ítem Laser Upgrade. Cada nivel sube el daño y, si hay prefab asignado, cambia el láser.
    public void MejorarLaser()
    {
        if (LaserLevel >= maxLaserLevel)
        {
            Debug.Log("Láser ya al máximo");
            return;
        }

        LaserLevel++;
        normalDamage = Mathf.RoundToInt(defaultNormalDamage * (1f + damageMultiplierPerLevel * LaserLevel));

        int idx = LaserLevel - 1;
        if (upgradedProjectilePrefabs != null && idx < upgradedProjectilePrefabs.Length && upgradedProjectilePrefabs[idx] != null)
        {
            normalProjectilePrefab = upgradedProjectilePrefabs[idx];
        }

        PlaySound(upgradeClip, normalVolume, useRandomPitch: false);
        Debug.Log($"Láser mejorado a nivel {LaserLevel} (daño {normalDamage})");
    }

    // Configura el proyectil recién creado para que haga daño
    private void ConfigurarProyectil(GameObject proyectil, int danio, float radio)
    {
        ProyectilJugador pj = proyectil.GetComponent<ProyectilJugador>();
        if (pj == null) pj = proyectil.AddComponent<ProyectilJugador>();

        pj.danio = danio;
        pj.radioExplosion = radio;
        if (pj.vfxImpactoPrefab == null) pj.vfxImpactoPrefab = laserImpactVfxPrefab;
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

            if (Vector3.Distance(startPos, bomb.transform.position) >= bombDetonationDistance || BombaTocaEnemigo(bomb.transform.position))
            {
                DetonateBomb(bomb.transform.position);
                Destroy(bomb);
                yield break;
            }

            yield return null;
        }
    }

    private bool BombaTocaEnemigo(Vector3 pos)
    {
        Collider[] cols = Physics.OverlapSphere(pos, bombContactRadius, ~0, QueryTriggerInteraction.Collide);
        foreach (Collider c in cols)
        {
            if (c.GetComponentInParent<IDaniable>() != null) return true;
        }
        return false;
    }

    public void DetonateBomb(Vector3 explosionPos)
    {
        // Daño en área a enemigos/boss y limpieza de balas enemigas (como en Star Fox)
        ProyectilJugador.DanioEnArea(explosionPos, bombExplosionRadius, bombDamage);

        foreach (Collider c in Physics.OverlapSphere(explosionPos, bombExplosionRadius, ~0, QueryTriggerInteraction.Collide))
        {
            BalaEnemiga bala = c.GetComponentInParent<BalaEnemiga>();
            if (bala != null) Destroy(bala.gameObject);
        }

        if (bombExplosionVfxPrefab != null)
        {
            GameObject explosion = Instantiate(bombExplosionVfxPrefab, explosionPos, Quaternion.identity);
            Destroy(explosion, explosionLifetime);
        }

        // Gran destello + explosión + sacudida (añadido por AG)
        EfectosVisuales.Destello(explosionPos, Color.white, 30f, 0.3f);
        EfectosVisuales.Explosion(explosionPos, 3f);
        EfectosVisuales.Sacudir(0.6f);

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
            ConfigurarProyectil(projectile, normalDamage, 0f);
            if (LaserLevel > 0) projectile.transform.localScale *= 1f + projectileScalePerLevel * LaserLevel;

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
            ConfigurarProyectil(heavyProjectile, chargedDamage, chargedExplosionRadius);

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