using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class LaserShoot : MonoBehaviour
{
    public GameObject normalProjectilePrefab;
    public GameObject chargedProjectilePrefab;

    public Transform[] gunPoints; // GunLeft i GunRight
    public Transform aimPoint;    // L'esfera AimPoint

    [Header("Punta de la Nave (Disparo Cargado)")]
    public GameObject cargaEnPuntaObjeto;
    public bool respetarColorOriginalDelPrefab = false;
    private Transform padreOriginalCarga;
    private Vector3 posicionLocalOriginalCarga;
    private bool tieneReferenciaCargaOriginal = false;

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
    public float bombDetonationDistance = 50f;
    public float bombExplosionRadius = 25f;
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
    public float chargedReleaseGraceTime = 0.2f;

    [Header("Disparo Cargado Autodirigido (añadido por AG)")]
    public float radioBusquedaObjetivo = 300;
    public float anguloMaximoObjetivo = 90f;
    public float velocidadGiroInnerCarga = 540f;
    public float escalaMinCarga = 0.02f;
    public float escalaMaxCarga = 0.05f;
    public float duracionEncogimientoCancelar = 0.14f;
    private Coroutine encogimientoRoutine;
    public float velocidadGiroAutoguiado = 22f;


    [Header("Impacto de proyectiles (añadido por AG)")]
    public float chargedExplosionRadius = 4f;   // Daño en área del disparo cargado
    public GameObject laserImpactVfxPrefab;     // Opcional: chispa al impactar
    public float bombContactRadius = 4f;        // La bomba explota antes si toca a un enemigo

    [Header("Laser Upgrade (añadido por AG)")]
    public int maxLaserLevel = 2;                       // 0 = base, 1 = mejora, 2 = hyper
    public float damageMultiplierPerLevel = 1f;         // +100% de daño por nivel
    public float projectileScalePerLevel = 0.35f;       // El láser se ve más gordo con cada nivel
    public GameObject[] upgradedProjectilePrefabs;      // Opcional: [0] prefab nivel 1, [1] prefab nivel 2 (otro color)
    public AudioClip upgradeClip;
    public int LaserLevel { get; private set; } = 0;

    [Header("Fogonazo en cañones")]
    public GameObject muzzleFlashPrefab;
    public float muzzleFlashLifetime = 0.22f;
    public float muzzleForwardOffset = 0.6f;
    public float muzzleBaseScale = 0.45f;
    public Color[] muzzleColorsPorNivel = new Color[]
    {
        new Color(0.4f, 0.7f, 1f),   // Nivel 0: azul estilo escudo
        new Color(0.35f, 1f, 0.4f),  // Nivel 1: verde mejora
        new Color(1f, 0.85f, 0.25f)  // Nivel 2: dorado hyper
    };

    private MaterialPropertyBlock muzzleMpb;
    private CrosshairFollow crosshairFollow;

    private bool isCharging = false;
    private bool chargeReadyPlayed = false;
    private float nextBombTime = 0f;

    private Transform objetivoBloqueado = null;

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

        if (aimPoint != null)
            crosshairFollow = aimPoint.GetComponent<CrosshairFollow>();
        if (crosshairFollow == null)
            crosshairFollow = GetComponentInChildren<CrosshairFollow>();

        if (cargaEnPuntaObjeto != null)
        {
            padreOriginalCarga = cargaEnPuntaObjeto.transform.parent;
            posicionLocalOriginalCarga = cargaEnPuntaObjeto.transform.localPosition;
            tieneReferenciaCargaOriginal = true;

            cargaEnPuntaObjeto.transform.localScale = Vector3.one * escalaMinCarga;
            cargaEnPuntaObjeto.SetActive(false);
        }

        currentBombs = Mathf.Clamp(currentBombs, 0, maxBombs);
        muzzleMpb = new MaterialPropertyBlock();
        GuardarEstadoInicialLaser();
    }

    void Update()
    {
        HandleShootingInput();
        HandleBombInput();
    }

    private Color ObtenerColorNivelActual()
    {
        if (muzzleColorsPorNivel != null && muzzleColorsPorNivel.Length > 0)
        {
            int idx = Mathf.Clamp(LaserLevel, 0, muzzleColorsPorNivel.Length - 1);
            Color c = muzzleColorsPorNivel[idx];
            c.a = 1f;
            return c;
        }

        Color fallback = EfectosVisuales.ColorEscudo;
        fallback.a = 1f;
        return fallback;
    }

    private void AplicarColorNivel(GameObject objetivo, Color colorNivel)
    {
        if (objetivo == null) return;
        colorNivel.a = 1f;

        foreach (ParticleSystem ps in objetivo.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = colorNivel;
        }

        if (muzzleMpb == null) muzzleMpb = new MaterialPropertyBlock();
        foreach (Renderer r in objetivo.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            r.GetPropertyBlock(muzzleMpb);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
                muzzleMpb.SetColor("_BaseColor", colorNivel);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color"))
                muzzleMpb.SetColor("_Color", colorNivel);
            r.SetPropertyBlock(muzzleMpb);
        }
    }

    private int ObtenerDanioCargadoActual()
    {
        float multiplicador = 1f + damageMultiplierPerLevel * LaserLevel;
        return Mathf.RoundToInt(chargedDamage * multiplicador);
    }

    private Transform BuscarEnemigoMasCercano()
    {
        Vector3 origen = cargaEnPuntaObjeto != null ? cargaEnPuntaObjeto.transform.position : transform.position;
        Vector3 forwardReferencia = transform.forward.sqrMagnitude > 0.0001f ? transform.forward.normalized : Vector3.forward;

        Collider[] hits = Physics.OverlapSphere(origen, radioBusquedaObjetivo, ~0, QueryTriggerInteraction.Collide);
        Transform mejorEnCono = null;
        float mejorDistConoSqr = float.MaxValue;

        Transform mejorGlobal = null;
        float mejorDistGlobalSqr = float.MaxValue;

        foreach (Collider hit in hits)
        {
            if (hit == null) continue;
            if (hit.GetComponentInParent<MoveShip>() != null) continue;

            IDaniable daniable = hit.GetComponentInParent<IDaniable>();
            bool esEnemigo = daniable != null || hit.CompareTag("Enemy") ||
                (hit.transform.parent != null && hit.transform.parent.CompareTag("Enemy"));
            if (!esEnemigo) continue;

            Transform candidato = daniable != null ? ((MonoBehaviour)daniable).transform : hit.transform;
            if (candidato == null || !candidato.gameObject.activeInHierarchy) continue;

            Vector3 haciaEl = candidato.position - origen;
            float distSqr = haciaEl.sqrMagnitude;
            if (distSqr <= 0.01f) continue;

            if (distSqr < mejorDistGlobalSqr)
            {
                mejorDistGlobalSqr = distSqr;
                mejorGlobal = candidato;
            }

            float angulo = Vector3.Angle(forwardReferencia, haciaEl.normalized);
            if (angulo <= anguloMaximoObjetivo && distSqr < mejorDistConoSqr)
            {
                mejorDistConoSqr = distSqr;
                mejorEnCono = candidato;
            }
        }

        return mejorEnCono != null ? mejorEnCono : mejorGlobal;
    }

    private void MostrarCarga()
    {
        if (encogimientoRoutine != null)
        {
            StopCoroutine(encogimientoRoutine);
            encogimientoRoutine = null;
        }

        Color colorNivel = ObtenerColorNivelActual();

        if (cargaEnPuntaObjeto != null)
        {
            if (tieneReferenciaCargaOriginal && padreOriginalCarga != null)
            {
                if (cargaEnPuntaObjeto.transform.parent != padreOriginalCarga)
                    cargaEnPuntaObjeto.transform.SetParent(padreOriginalCarga, false);

                cargaEnPuntaObjeto.transform.localPosition = posicionLocalOriginalCarga;
            }

            bool recienActivado = !cargaEnPuntaObjeto.activeSelf;
            if (recienActivado)
                cargaEnPuntaObjeto.SetActive(true);

            float progreso = chargeThreshold > 0.001f ? Mathf.Clamp01(holdTimer / chargeThreshold) : 1f;
            float ease = 1f - Mathf.Pow(1f - progreso, 2.5f);
            float escalaActual = Mathf.Lerp(escalaMinCarga, escalaMaxCarga, ease);
            cargaEnPuntaObjeto.transform.localScale = Vector3.one * escalaActual;

            if (!respetarColorOriginalDelPrefab)
                AplicarColorNivel(cargaEnPuntaObjeto, colorNivel);

            foreach (ParticleSystem ps in cargaEnPuntaObjeto.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                if (recienActivado || !ps.isPlaying)
                    ps.Play(true);
            }
        }

        if (crosshairFollow != null && holdTimer >= 0.12f)
        {
            crosshairFollow.FijarObjetivoCarga(objetivoBloqueado, ObtenerColorNivelActual(), velocidadGiroInnerCarga);
        }
    }

    private void OcultarCarga()
    {
        if (encogimientoRoutine != null)
        {
            StopCoroutine(encogimientoRoutine);
            encogimientoRoutine = null;
        }

        if (cargaEnPuntaObjeto != null)
        {
            foreach (ParticleSystem ps in cargaEnPuntaObjeto.GetComponentsInChildren<ParticleSystem>(true))
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            cargaEnPuntaObjeto.transform.localScale = Vector3.one * escalaMinCarga;
            cargaEnPuntaObjeto.SetActive(false);
        }

        if (crosshairFollow != null)
            crosshairFollow.LiberarObjetivoCarga();

        objetivoBloqueado = null;
    }

    private void EncogerYDesaparecerCarga()
    {
        if (crosshairFollow != null)
            crosshairFollow.LiberarObjetivoCarga();

        objetivoBloqueado = null;

        if (cargaEnPuntaObjeto == null || !cargaEnPuntaObjeto.activeInHierarchy)
        {
            if (cargaEnPuntaObjeto != null)
                cargaEnPuntaObjeto.SetActive(false);
            return;
        }

        if (encogimientoRoutine != null)
            StopCoroutine(encogimientoRoutine);

        encogimientoRoutine = StartCoroutine(RutinaEncogerCarga());
    }

    private IEnumerator RutinaEncogerCarga()
    {
        Vector3 escalaInicial = cargaEnPuntaObjeto.transform.localScale;
        float duracion = Mathf.Max(0.03f, duracionEncogimientoCancelar);
        float tiempo = 0f;

        while (tiempo < duracion && cargaEnPuntaObjeto != null)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);
            cargaEnPuntaObjeto.transform.localScale = Vector3.Lerp(escalaInicial, Vector3.zero, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        if (cargaEnPuntaObjeto != null)
        {
            foreach (ParticleSystem ps in cargaEnPuntaObjeto.GetComponentsInChildren<ParticleSystem>(true))
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            cargaEnPuntaObjeto.transform.localScale = Vector3.one * escalaMinCarga;
            cargaEnPuntaObjeto.SetActive(false);
        }

        encogimientoRoutine = null;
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
        OcultarCarga();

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

        if (proyectil.GetComponentInChildren<Collider>(true) == null)
        {
            SphereCollider col = proyectil.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.25f;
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
        Collider[] hits = Physics.OverlapSphere(explosionPos, bombExplosionRadius, ~0, QueryTriggerInteraction.Collide);
        int daniables = 0;
        foreach (Collider c in hits)
            if (c.GetComponentInParent<IDaniable>() != null) daniables++;

        // Daño en área a enemigos/boss y limpieza de balas enemigas (como en Star Fox)
        ProyectilJugador.DanioEnArea(explosionPos, bombExplosionRadius, bombDamage);

        foreach (Collider c in hits)
        {
            BalaEnemiga bala = c.GetComponentInParent<BalaEnemiga>();
            if (bala != null) Destroy(bala.gameObject);
        }

        if (bombExplosionVfxPrefab != null)
        {
            GameObject explosion = Instantiate(bombExplosionVfxPrefab, explosionPos, Quaternion.identity);
            ExplosionBomba pulso = explosion.GetComponentInChildren<ExplosionBomba>();
            if (pulso != null) pulso.ConfigurarRadio(bombExplosionRadius);

            Destroy(explosion, explosionLifetime);
        }

        // Gran destello + explosión + sacudida (añadido por AG)
        EfectosVisuales.Destello(explosionPos, Color.white, 30f, 0.3f);
        EfectosVisuales.Explosion(explosionPos, 3f);
        EfectosVisuales.Sacudir(0.6f);

        PlaySound(bombExplosionClip, bombVolume, useRandomPitch: true);
    }

    private void SpawnMuzzleFlash(Transform gunPoint, Quaternion rotation, Vector3 direction, float escalaExtra = 1f)
    {
        if (muzzleFlashPrefab == null || gunPoint == null) return;

        int idx = (muzzleColorsPorNivel != null && muzzleColorsPorNivel.Length > 0)
            ? Mathf.Clamp(LaserLevel, 0, muzzleColorsPorNivel.Length - 1)
            : 0;
        Color colorNivel = (muzzleColorsPorNivel != null && muzzleColorsPorNivel.Length > 0)
            ? muzzleColorsPorNivel[idx]
            : EfectosVisuales.ColorEscudo;
        colorNivel.a = 1f;

        Vector3 spawnPos = gunPoint.position + direction.normalized * muzzleForwardOffset;
        GameObject flash = Instantiate(muzzleFlashPrefab, spawnPos, rotation);

        float escalaPico = muzzleBaseScale * (1f + projectileScalePerLevel * 0.4f * LaserLevel) * escalaExtra;
        flash.transform.localScale = Vector3.zero;

        ParticleSystem ps = flash.GetComponentInChildren<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.startColor = colorNivel;
            ps.Play();
        }

        if (muzzleMpb == null) muzzleMpb = new MaterialPropertyBlock();
        foreach (Renderer r in flash.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            r.GetPropertyBlock(muzzleMpb);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
                muzzleMpb.SetColor("_BaseColor", colorNivel);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color"))
                muzzleMpb.SetColor("_Color", colorNivel);
            r.SetPropertyBlock(muzzleMpb);
        }

        StartCoroutine(AnimarPulsoMuzzle(flash, spawnPos, escalaPico, Mathf.Max(0.05f, muzzleFlashLifetime)));
    }

    private IEnumerator AnimarPulsoMuzzle(GameObject flash, Vector3 posicionFija, float escalaPico, float duracion)
    {
        float elapsed = 0f;
        while (flash != null && elapsed < duracion)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duracion);

            // Crece hasta 1.0 en la primera mitad y se encoge hasta 0 en la segunda mitad
            float curvaPulso = t < 0.4f
                ? Mathf.SmoothStep(0f, 1f, t / 0.4f)
                : Mathf.SmoothStep(1f, 0f, (t - 0.4f) / 0.6f);

            flash.transform.position = posicionFija;
            flash.transform.localScale = Vector3.one * (escalaPico * curvaPulso);
            yield return null;
        }

        if (flash != null)
            Destroy(flash);
    }

    void HandleShootingInput()
    {
        if (encogimientoRoutine != null)
        {
            StopCoroutine(encogimientoRoutine);
            encogimientoRoutine = null;
        }

        if (Mouse.current == null) return;

        bool wasPressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool isPressing = Mouse.current.leftButton.isPressed;
        bool wasReleased = Mouse.current.leftButton.wasReleasedThisFrame;

        if (wasPressed)
        {
            isCharging = true;
            chargeReadyPlayed = false;
            holdTimer = 0f;
            objetivoBloqueado = null;
            PlaySound(chargeStartClip, chargeSoundVolume, useRandomPitch: false);
        }

        if (isPressing && isCharging)
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= 0.15f)
            {
                if (objetivoBloqueado == null || !objetivoBloqueado.gameObject.activeInHierarchy)
                    objetivoBloqueado = BuscarEnemigoMasCercano();

                MostrarCarga();
            }

            if (!chargeReadyPlayed && holdTimer >= chargeThreshold)
            {
                chargeReadyPlayed = true;
                PlaySound(chargeReadyClip, chargeSoundVolume, useRandomPitch: false);
            }
        }

        if (wasReleased)
        {
            float umbralDisparoCargado = chargeThreshold + Mathf.Max(0f, chargedReleaseGraceTime);
            bool disparoCargadoValido = isCharging && holdTimer >= umbralDisparoCargado;

            Transform objetivoAlSoltar = objetivoBloqueado;
            if (disparoCargadoValido)
            {
                OcultarCarga();
                ShootChargedLaser(objetivoAlSoltar);
            }
            else
            {
                EncogerYDesaparecerCarga();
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

            SpawnMuzzleFlash(gunPoint, rotation, direction, 1f);
            EfectosVisuales.Destello(gunPoint.position, EfectosVisuales.ColorEscudo, 1.4f, 0.07f);
        }
    }

    void ShootChargedLaser(Transform objetivoFinal)
    {
        GameObject prefabToUse = chargedProjectilePrefab != null ? chargedProjectilePrefab : normalProjectilePrefab;
        if (prefabToUse == null) return;

        PlaySound(chargedLaserClip, chargedVolume, useRandomPitch: true);

        Vector3 spawnPos = cargaEnPuntaObjeto != null ? cargaEnPuntaObjeto.transform.position : transform.position;
        Color colorNivel = ObtenerColorNivelActual();
        int danioFinal = ObtenerDanioCargadoActual();

        Vector3 direction = (objetivoFinal != null && objetivoFinal.gameObject.activeInHierarchy)
            ? (objetivoFinal.position - spawnPos).normalized
            : (transform.forward.sqrMagnitude > 0.0001f ? transform.forward.normalized : Vector3.forward);

        Quaternion rotation = Quaternion.LookRotation(direction);

        GameObject heavyProjectile = Instantiate(prefabToUse, spawnPos, rotation);
        if (LaserLevel > 0)
            heavyProjectile.transform.localScale *= 1f + projectileScalePerLevel * 0.25f * LaserLevel;

        ProyectilCargadoAutodirigido autodirigida = heavyProjectile.GetComponent<ProyectilCargadoAutodirigido>();
        if (autodirigida == null)
            autodirigida = heavyProjectile.AddComponent<ProyectilCargadoAutodirigido>();

        autodirigida.velocidadGiroObjetivo = velocidadGiroAutoguiado;
        autodirigida.Inicializar(
            objetivoFinal,
            direction,
            chargedSpeed,
            danioFinal,
            chargedExplosionRadius,
            colorNivel,
            laserImpactVfxPrefab
        );

        EfectosVisuales.Destello(spawnPos, colorNivel, 1.8f, 0.08f);
    }

    void PlaySound(AudioClip clip, float volume, bool useRandomPitch)
    {
        if (audioSource == null || clip == null) return;

        audioSource.pitch = useRandomPitch ? Random.Range(pitchVariation.x, pitchVariation.y) : 1f;
        audioSource.PlayOneShot(clip, volume);
    }
}