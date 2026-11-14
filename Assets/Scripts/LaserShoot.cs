using UnityEngine;
using UnityEngine.InputSystem;

public class LaserShoot : MonoBehaviour
{
    public GameObject normalProjectilePrefab;
    public GameObject chargedProjectilePrefab;

    public Transform[] gunPoints;
    public Transform aimPoint;

    public float projectileSpeed;
    public float chargedSpeed;

    public float holdTimer;
    public float chargeThreshold;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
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
        if(normalProjectilePrefab == null || gunPoints.Length == 0) return;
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

            Destroy(projectile,  4.0f);
        }
    }

    void ShootChargedLaser()
    {
        GameObject prefabToUse = chargedProjectilePrefab != null ? chargedProjectilePrefab : normalProjectilePrefab;

        if (prefabToUse == null || gunPoints.Length == 0) return;

        foreach (Transform gun in gunPoints)
        {
            Vector3 direction = (aimPoint != null) ? (aimPoint.position - gun.position).normalized : gun.forward;
            Quaternion rotation = Quaternion.LookRotation(direction);

            GameObject heavyProjectile = Instantiate(prefabToUse, gun.position, rotation);
            Rigidbody rb = heavyProjectile.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = direction * chargedSpeed;
            }
            
            heavyProjectile.transform.localScale *= 1.5f;

            Destroy(heavyProjectile, 5f);
        }
    }
}
