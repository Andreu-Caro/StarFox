using UnityEngine;
using UnityEngine.InputSystem;

public class LaserShoot : MonoBehaviour
{
    public GameObject normalProjectilePrefab;
    public GameObject chargedProjectilePrefab;

    [Header("Referències")]
    public Transform[] gunPoints; // GunLeft i GunRight
    public Transform aimPoint;    // L'esfera AimPoint

    public float projectileSpeed = 80f;
    public float chargedSpeed = 50f;

    public float holdTimer;
    public float chargeThreshold = 1.5f;

    void Update()
    {
        HandleShootingInput();
    }

    void HandleShootingInput()
    {
        if (Mouse.current == null) return;

        bool isPressing = Mouse.current.leftButton.isPressed;
        bool wasReleased = Mouse.current.leftButton.wasReleasedThisFrame;

        if (isPressing)
        {
            holdTimer += Time.deltaTime;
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
        }
    }

    void ShootNormalLaser()
    {
        if (normalProjectilePrefab == null || gunPoints.Length == 0) return;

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
}