using UnityEngine;
using UnityEngine.InputSystem;

public class CheckpointManager : MonoBehaviour
{
    [Header("Referencias del Jugador")]
    public Transform nave;   
    public Transform camara;

    [Header("Puntos del Nivel")]
    public Transform punto0Inicio;
    public Transform checkpoint1;
    public Transform checkpoint2;
    public Transform punto3Boss;

    private int indiceUltimoCheckpoint = 0;
    private bool vieneDeRecarga = false;
    private CameraController camController;

    private float posXInicialTarget;
    private float alturaInicialTarget;
    private float offsetZTarget;
    private float alturaInicialCamara;
    private Vector3 offsetCamaraSinTarget;


    public static System.Action<int> OnCheckpoint;

    private Transform[] Puntos => new Transform[] { punto0Inicio, checkpoint1, checkpoint2, punto3Boss };

    void Awake()
    {
        vieneDeRecarga = EstadoPartida.recargaPendiente;
        EstadoPartida.esReaparicion = vieneDeRecarga;
        if (!vieneDeRecarga)
        {
            EstadoPartida.NuevaPartida();
        }
        EstadoPartida.recargaPendiente = false;
    }

    void Start()
    {
        if (camara == null && Camera.main != null)
        {
            camara = Camera.main.transform;
        }

        if (camara != null)
        {
            alturaInicialCamara = camara.position.y;
            camController = camara.GetComponent<CameraController>();
        }

        if (camController != null && camController.followTarget != null && nave != null)
        {
            posXInicialTarget = camController.followTarget.position.x;
            alturaInicialTarget = camController.followTarget.position.y;
            offsetZTarget = camController.followTarget.position.z - nave.position.z;
        }
        else if (nave != null && camara != null)
        {
            offsetCamaraSinTarget = camara.position - nave.position;
        }

        // Tras una recarga colocamos la nave en el punto guardado
        indiceUltimoCheckpoint = vieneDeRecarga ? EstadoPartida.indicePunto : 0;
        if (indiceUltimoCheckpoint > 0)
        {
            IrAPunto(Puntos[indiceUltimoCheckpoint]);
        }
    }

    void Update()
    {
        if (Keyboard.current == null || nave == null) return;

        // Teclas 0-3: recargan la escena y empiezan en el punto
        if (Keyboard.current.digit0Key.wasPressedThisFrame || Keyboard.current.numpad0Key.wasPressedThisFrame)
        {
            EstadoPartida.RecargarEnPunto(0);
        }
        else if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
        {
            EstadoPartida.RecargarEnPunto(1);
        }
        else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
        {
            EstadoPartida.RecargarEnPunto(2);
        }
        else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
        {
            EstadoPartida.RecargarEnPunto(3);
        }
    }

    public void IrAPunto(Transform destino)
    {
        if (destino == null || nave == null) return;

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

        Rigidbody rb = nave.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.position = nave.position;
        }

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
    }

    public void RegistrarCheckpoint(Transform punto)
    {
        if (punto == null) return;

        int indice = Mathf.Min(IndiceDePunto(punto), 2);
        if (indice > indiceUltimoCheckpoint)
        {
            indiceUltimoCheckpoint = indice;
            OnCheckpoint?.Invoke(indice);
        }
    }

    // Tras perder una vida recarga la escena y reaparece en el último checkpoint
    public void ReaparecerEnUltimoCheckpoint()
    {
        EstadoPartida.RecargarEnPunto(indiceUltimoCheckpoint);
    }

    private int IndiceDePunto(Transform t)
    {
        Transform[] puntos = Puntos;

        for (int i = puntos.Length - 1; i >= 0; i--)
        {
            Transform p = puntos[i];
            if (p == null) continue;
            if (t == p || t.IsChildOf(p) || p.IsChildOf(t)) return i;
        }

        int mejor = 0;
        float mejorDist = float.MaxValue;
        for (int i = 0; i < puntos.Length; i++)
        {
            if (puntos[i] == null) continue;
            float d = Mathf.Abs(puntos[i].position.z - t.position.z);
            if (d < mejorDist)
            {
                mejorDist = d;
                mejor = i;
            }
        }
        return mejor;
    }
}
