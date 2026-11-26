using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ItemPickup : MonoBehaviour
{
    public enum ItemType
    {
        SmartBomb,
        LaserUpgrade,
        OneUp,
        SupplyRing,
        SupplyRing2
    }

    public ItemType itemType = ItemType.SmartBomb;
    public int amount = 1;
    public float shieldRestoreAmount = 25f;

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

        SistemaEscudoYVidas escudoVidas = other.GetComponentInParent<SistemaEscudoYVidas>();
        if (escudoVidas == null) escudoVidas = other.GetComponentInChildren<SistemaEscudoYVidas>();
        if (escudoVidas == null) escudoVidas = FindFirstObjectByType<SistemaEscudoYVidas>();

        if (laser == null && escudoVidas == null && !other.CompareTag("Player"))
            return;

        collected = true;
        ApplyEffect(laser, escudoVidas);

        if (pickupParticlePrefab != null)
        {
            ParticleSystem fx = Instantiate(pickupParticlePrefab, transform.position, Quaternion.identity);
            fx.Play();
            float life = fx.main.duration + fx.main.startLifetime.constantMax + 0.5f;
            Destroy(fx.gameObject, life);
        }

        Destroy(gameObject);
    }

    private void ApplyEffect(LaserShoot laser, SistemaEscudoYVidas escudoVidas)
    {
        switch (itemType)
        {
            case ItemType.SmartBomb:
                if (laser != null)
                    laser.currentBombs += amount;
                break;

            case ItemType.LaserUpgrade:
               if(laser != null)
                laser.UpgradeLaser(amount);
                break;

            case ItemType.SupplyRing:
                if (escudoVidas != null)
                {
                    escudoVidas.RecuperarEscudo(shieldRestoreAmount);
                }
                break;

            case ItemType.SupplyRing2:
                if (escudoVidas != null)
                {
                    escudoVidas.RecargarEscudoCompleto();
                }
                break;


            case ItemType.OneUp:
                if (escudoVidas != null)
                    escudoVidas.vidasActuales += amount;
                break;
        }
    }
}