using UnityEngine;

public class ActivadorCheckpoint : MonoBehaviour
{
    [Header("Referencias")]
    public CheckpointManager gestorCheckpoints;
    public Transform puntoReaparicionAsociado; 

    [Header("Feedback (opcional)")]
    public CheckpointVisual visual;            
    public AudioClip sonidoCheckpoint;
    [Range(0f, 1f)] public float volumen = 0.8f;

    private bool activado = false;

    void Awake()
    {
        foreach (Collider c in GetComponents<Collider>())
        {
            c.isTrigger = true;
        }

        if (gestorCheckpoints == null)
            gestorCheckpoints = FindFirstObjectByType<CheckpointManager>();

        if (visual == null)
            visual = GetComponentInChildren<CheckpointVisual>(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (activado) return;
        if (!other.CompareTag("Player") && other.GetComponentInParent<MoveShip>() == null) return;

        activado = true;

        if (gestorCheckpoints != null)
        {
            gestorCheckpoints.RegistrarCheckpoint(puntoReaparicionAsociado != null ? puntoReaparicionAsociado : transform);
        }

        if (visual != null)
            visual.ActivarEfectoCruce();

        GestorAudio.Sonar(sonidoCheckpoint, GestorAudio.Instancia != null ? GestorAudio.Instancia.checkpoint : null, other.transform.position, volumen);
    }
}
