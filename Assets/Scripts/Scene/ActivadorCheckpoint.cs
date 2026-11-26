using UnityEngine;

public class ActivadorCheckpoint : MonoBehaviour
{
    [Header("Referencias")]
    public CheckpointManager gestorCheckpoints;
    public Transform puntoReaparicionAsociado; // Arrastra aquí su hijo PuntoReaparicion_1 o 2

    private bool activado = false;

    private void OnTriggerEnter(Collider other)
    {
        if (activado) return;

        if (other.CompareTag("Player"))
        {
            activado = true;

            if (gestorCheckpoints != null && puntoReaparicionAsociado != null)
            {
                gestorCheckpoints.RegistrarCheckpoint(puntoReaparicionAsociado);
                Debug.Log("Checkpoint guardado: " + puntoReaparicionAsociado.name);
            }
        }
    }
}
