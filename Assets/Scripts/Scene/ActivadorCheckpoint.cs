using UnityEngine;

public class ActivadorCheckpoint : MonoBehaviour
{
    [Header("Referencias")]
    public CheckpointManager gestorCheckpoints;
    public Transform puntoReaparicionAsociado; // Arrastra aquí su hijo PuntoReaparicion_1 o 2

    [Header("Feedback (opcional)")]
    public CheckpointVisual visual;            // Si se deja vacío se busca en los hijos
    public AudioClip sonidoCheckpoint;
    [Range(0f, 1f)] public float volumen = 0.8f;

    private bool activado = false;

    void Awake()
    {
        // El collider de un activador SIEMPRE debe ser trigger.
        // (Boss_3 tenía un BoxCollider sólido de 50x15 que hacía de pared invisible.)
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
        // Como la escena se recarga al morir, "activado" se reinicia solo en cada vida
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
