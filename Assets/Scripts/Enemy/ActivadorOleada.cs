using UnityEngine;

public class ActivadorOleada : MonoBehaviour
{
    [Tooltip("Enemy_A de esta oleada")]
    public GameObject grupoEnemigos;

    private bool oleadaActivada = false;

    void Awake()
    {
        if (grupoEnemigos != null)
        {
            grupoEnemigos.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oleadaActivada || !other.CompareTag("Player")) return;

        oleadaActivada = true;
        if (grupoEnemigos != null)
        {
            grupoEnemigos.SetActive(true);
        }
    }
}