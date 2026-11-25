using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ItemPickup : MonoBehaviour
{
    public enum ItemType
    {
        SmartBomb,
        LaserUpgrade,
        OneUp
    }

    public ItemType itemType = ItemType.SmartBomb;
    public int amount = 1;

    public ParticleSystem pickupParticlePrefab;

    private bool collected = false;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        LaserShoot laser = other.GetComponentInParent<LaserShoot>();
        if (laser == null) laser = other.GetComponentInChildren<LaserShoot>();
        if (laser == null) laser = FindFirstObjectByType<LaserShoot>();

        if (laser == null && !other.CompareTag("Player"))
            return;

        collected = true;
        ApplyEffect(laser);

        if (pickupParticlePrefab != null)
        {
            ParticleSystem fx = Instantiate(pickupParticlePrefab, transform.position, Quaternion.identity);
            fx.Play();
            float life = fx.main.duration + fx.main.startLifetime.constantMax + 0.5f;
            Destroy(fx.gameObject, life);
        }

        Destroy(gameObject);
    }

    private void ApplyEffect(LaserShoot laser)
    {
        switch (itemType)
        {
            case ItemType.SmartBomb:
                if (laser != null)
                    laser.currentBombs += amount;
                break;

            case ItemType.LaserUpgrade:
                // Aquí conectas tu mejora de láser en LaserShoot (ej. laser.UpgradeLaser(amount);)
                Debug.Log($"Mejora de láser recogida (+{amount})");
                break;

            case ItemType.OneUp:
                // Aquí conectas tu vida extra / 1-Up en tu script de vidas/escudo (ej. vidasActuales += amount;)
                Debug.Log($"1-Up recogido (+{amount} vida)");
                break;
        }
    }
}