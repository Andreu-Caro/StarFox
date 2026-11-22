using UnityEngine;
using UnityEngine.InputSystem;

public class CheckpointManager : MonoBehaviour
{
    [Header("Referencias del Jugador")]
    public Transform nave;   // Arrastra aquí el objeto Ship
    public Transform camara; // Arrastra aquí la Main Camera

    [Header("Puntos del Nivel (Teclas 0, 1, 2, 3)")]
    public Transform punto0Inicio;
    public Transform checkpoint1;
    public Transform checkpoint2;
    public Transform punto3Boss;

    private Transform ultimoCheckpointAlcanzado;
    private CameraController camController;

    private float posXInicialTarget;
    private float alturaInicialTarget;
    private float offsetZTarget;
    private float alturaInicialCamara;
    private Vector3 offsetCamaraSinTarget;

    void Start()
    {
        ultimoCheckpointAlcanzado = punto0Inicio;

        if (camara == null && Camera.main != null)
        {
            camara = Camera.main.transform;
        }

        if (camara != null)
        {
            alturaInicialCamara = camara.position.y; // Conserva el 1.67 inicial
            camController = camara.GetComponent<CameraController>();
        }

        if (camController != null && camController.followTarget != null && nave != null)
        {
            posXInicialTarget = camController.followTarget.position.x;
            alturaInicialTarget = camController.followTarget.position.y; // Conserva el 1.67 inicial
            offsetZTarget = camController.followTarget.position.z - nave.position.z;
        }
        else if (nave != null && camara != null)
        {
            offsetCamaraSinTarget = camara.position - nave.position;
        }
    }

    void Update()
    {
        if (Keyboard.current == null || nave == null) return;

        if (Keyboard.current.digit0Key.wasPressedThisFrame || Keyboard.current.numpad0Key.wasPressedThisFrame)
        {
            IrAPunto(punto0Inicio);
        }
        else if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
        {
            IrAPunto(checkpoint1);
        }
        else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
        {
            IrAPunto(checkpoint2);
        }
        else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
        {
            IrAPunto(punto3Boss);
        }
    }

    public void IrAPunto(Transform destino)
    {
        if (destino == null || nave == null) return;

        // 1. Mueve followTarget y la nave manteniendo el 1.67 de altura en followTarget
        if (camController != null && camController.followTarget != null)
        {
            Transform target = camController.followTarget;
            Vector3 nuevaPosTarget = new Vector3(
                posXInicialTarget,
                alturaInicialTarget,
                destino.position.z + offsetZTarget
            );

            if (target.IsChildOf(nave))
            {
                nave.position = destino.position;
                target.position = nuevaPosTarget;
            }
            else
            {
                target.position = nuevaPosTarget;
                nave.position = destino.position;
            }
        }
        else
        {
            nave.position = destino.position;
        }

        // 2. Sincroniza el Rigidbody de la nave
        Rigidbody rb = nave.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.position = nave.position;
        }

        // 3. Sitúa la cámara a su distancia exacta y bloqueada en la altura inicial (1.67)
        if (camara != null)
        {
            if (camController != null && camController.followTarget != null)
            {
                Transform target = camController.followTarget;
                Vector3 posCam = target.position + (target.forward * -camController.followDistance);
                posCam.y = alturaInicialCamara;
                camara.position = posCam;
            }
            else if (!camara.IsChildOf(nave))
            {
                Vector3 posCam = destino.position + offsetCamaraSinTarget;
                posCam.y = alturaInicialCamara;
                camara.position = posCam;
            }
        }

        Physics.SyncTransforms();
        ultimoCheckpointAlcanzado = destino;
    }

    public void RegistrarCheckpoint(Transform punto)
    {
        if (punto != null)
        {
            ultimoCheckpointAlcanzado = punto;
        }
    }

    public void ReaparecerEnUltimoCheckpoint()
    {
        IrAPunto(ultimoCheckpointAlcanzado);
    }
}