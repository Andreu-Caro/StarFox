using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class ShipHealthController : MonoBehaviour
{
    public int maxShield;
    public int currentShield;
    public float hitInvulnerabilityDuration = 1f;

    public int startingLives;
    public int maxLives;
    public int currentLives;
    public Transform initialCheckpoint;
    public float respawnDelay;

    public MoveShip moveShip;
    public LaserShoot laserShoot;
    public GameObject shipExplosionVfx;

    private Vector3 lastCheckpointPosition;
    private Quaternion lastCheckpointRotation;
    private float hitInvulnTimer = 0f;
    private bool isRespawning = false;

    void Awake()
    {
        if (moveShip == null) moveShip = GetComponent<MoveShip>();
        if (laserShoot == null) laserShoot = GetComponent<LaserShoot>();
        currentLives = Mathf.Clamp(startingLives, 0, maxLives);

        if (initialCheckpoint != null)
        {
            SetCheckpoint(initialCheckpoint.position, initialCheckpoint.rotation);
        }
        else
        {
            SetCheckpoint(transform.position, transform.rotation);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (hitInvulnTimer > 0f)
        {
            hitInvulnTimer -= Time.deltaTime;
        }
    }

    public void SetCheckpoint(Vector3 position, Quaternion rotation)
    {
        lastCheckpointPosition = position;
        lastCheckpointRotation = rotation;
    }

    public void TakeShieldDamage(int damage)
    {
        if (damage <= 0 || isRespawning || hitInvulnTimer > 0f) return;

        if (moveShip != null && (moveShip.isInvulnerable || moveShip.isRolling))
            return;

        currentShield = Mathf.Clamp(currentShield - damage, 0, maxShield);
        hitInvulnTimer = hitInvulnerabilityDuration;

        if (currentShield <= 0)
        {
            StartCoroutine(RespawnOrGameOverRoutine());
        }
    }

    public void AddLife()
    {
        currentLives = Mathf.Clamp(currentLives + 1, 0, maxLives);
    }

    public void AddSmartBomb()
    {
        if (laserShoot == null) return;
        laserShoot.AddBombs(1);
    }

    private IEnumerator RespawnOrGameOverRoutine()
    {
        isRespawning = true;
        currentLives--;

        if (shipExplosionVfx != null)
        {
            GameObject explosion = Instantiate(shipExplosionVfx, transform.position, transform.rotation);
            Destroy(explosion, 2.5f);
        }

        SetShipVisualsActive(false);

        yield return new WaitForSeconds(respawnDelay);

        if (currentLives > 0)
        {
            currentShield = maxShield;
            transform.position = lastCheckpointPosition;
            transform.rotation = lastCheckpointRotation;

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = lastCheckpointPosition;
                rb.rotation = lastCheckpointRotation;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            SetShipVisualsActive(true);
            hitInvulnTimer = 1.5f;
            isRespawning = false;
        }
        else
        {
            //SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private void SetShipVisualsActive(bool active)
    {
        if (moveShip != null && moveShip.shipModel != null)
        {
            moveShip.shipModel.gameObject.SetActive(active);
        }
        else
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (moveShip != null && r.gameObject == moveShip.barrelRollEffectObject) continue;
                r.enabled = active;
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (moveShip != null && (moveShip.isInvulnerable || moveShip.isRolling))
            return;

        if (collision.gameObject.transform.IsChildOf(transform))
            return;

        TakeShieldDamage(25);
    }
}
