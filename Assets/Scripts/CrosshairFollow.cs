using UnityEngine;
using UnityEngine.InputSystem;

public class CrosshairFollow : MonoBehaviour
{
    public GameObject crosshairOuter;
    public GameObject crosshairInner;

    public float lockOnRadius;
    public string enemyTag;

    private Camera mainCamera;
    private Transform lockedEnemy;

    void Start()
    {
        mainCamera = Camera.main;

        if (crosshairInner != null)
        {
            crosshairInner.SetActive(false);
        }
    }

    void LateUpdate()
    {

        bool isCharging = Mouse.current != null && Mouse.current.leftButton.isPressed;

        if (isCharging)
        {
            if (lockedEnemy == null)
            {
                lockedEnemy = FindNearestEnemyToScreenPoint();
            }

            if (lockedEnemy != null)
            {
                if (crosshairInner != null)
                {
                    crosshairInner.SetActive(true);

                    crosshairInner.transform.position = Vector3.Lerp(
                        crosshairInner.transform.position,
                        lockedEnemy.position,
                        Time.deltaTime * 15f
                    );
                }
            }
            else
            {
                if (crosshairInner != null) crosshairInner.SetActive(false);
            }
        }
        else
        {
            lockedEnemy = null;
            if (crosshairInner != null)
            {
                crosshairInner.SetActive(false);
            }
        }
    }

    Transform FindNearestEnemyToScreenPoint()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
        Transform nearest = null;
        float minDistance = lockOnRadius;
        Vector3 screenCenter = mainCamera.WorldToScreenPoint(transform.position);

        foreach (GameObject enemy in enemies)
        {
            Vector3 enemyScreenPoint = mainCamera.WorldToScreenPoint(enemy.transform.position);

            if (enemyScreenPoint.z > 0f)
            {
                float dist = Vector2.Distance(screenCenter, enemyScreenPoint);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearest = enemy.transform;
                }
            }
        }
        return nearest;
    }
}