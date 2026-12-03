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

    private int indiceUltimoCheckpoint = 0;
    private bool vieneDeRecarga = false;
    private CameraController camController;

    private float posXInicialTarget;
    private float alturaInicialTarget;
    private float offsetZTarget;
    private float alturaInicialCamara;
    private Vector3 offsetCamaraSinTarget;

    public int IndiceUltimoCheckpoint => indiceUltimoCheckpoint;

    // Aviso para los diálogos (1 = checkpoint 1, 2 = checkpoint 2)
    public static System.Action<int> OnCheckpoint;

    private Transform[] Puntos => new Transform[] { punto0Inicio, checkpoint1, checkpoint2, punto3Boss };

    void Awake()
    {
        // Awake se ejecuta antes que cualquier Start: decidimos aquí si es una partida nueva
        // o una recarga tras morir / pulsar 0-3, para que SistemaEscudoYVidas lea bien las vidas.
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

        // Teclas 0-3: recargan la escena y empiezan en el punto pedido.
        // Recargar (en vez de solo teletransportar) garantiza que enemigos, oleadas y boss estén en su estado inicial.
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
    }

    // Lo llama ActivadorCheckpoint al cruzar un aro. Solo avanza (nunca retrocede de checkpoint).
    public void RegistrarCheckpoint(Transform punto)
    {
        if (punto == null) return;

        // El punto 3 (boss) solo sirve para la tecla 3: el enunciado pide 2 checkpoints,
        // así que morir contra el boss devuelve al checkpoint 2.
        int indice = Mathf.Min(IndiceDePunto(punto), 2);
        if (indice > indiceUltimoCheckpoint)
        {
            indiceUltimoCheckpoint = indice;
            Debug.Log("Checkpoint guardado: " + indice + " (" + punto.name + ")");
            OnCheckpoint?.Invoke(indice);
        }
    }

    // Tras perder una vida: recarga la escena y reaparece en el último checkpoint
    public void ReaparecerEnUltimoCheckpoint()
    {
        EstadoPartida.RecargarEnPunto(indiceUltimoCheckpoint);
    }

    // Traduce el Transform que pasa el activador (p. ej. PuntoReaparicion_1) al índice 0-3
    private int IndiceDePunto(Transform t)
    {
        Transform[] puntos = Puntos;

        for (int i = puntos.Length - 1; i >= 0; i--)
        {
            Transform p = puntos[i];
            if (p == null) continue;
            if (t == p || t.IsChildOf(p) || p.IsChildOf(t)) return i;
        }

        // Si no hay relación de jerarquía, usa el punto más cercano en Z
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
