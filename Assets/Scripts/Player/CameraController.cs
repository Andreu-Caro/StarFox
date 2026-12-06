using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform player;
    public Transform followTarget;

    [Header("Distancia")]
    public float followDistance = 16f;

    [Header("Persecución estilo Star Fox 64")]
    [Range(0f, 1f)] public float followFactorX = 0.65f;
    [Range(0f, 1f)] public float followFactorY = 0.55f;
    public float smoothTimeX = 0.08f;
    public float smoothTimeY = 0.08f;
    public float minCameraY = 0.5f;

    [Header("Giro con la nave")]
    public MoveShip moveShip;                   // el script MoveShip de la nave (si se deja vacío, se busca en 'player')
    public Transform shipModel;                 // el hijo que gira (si se deja vacío, se coge el de MoveShip)
    [Range(-1f, 1f)] public float rollFollowFactor = 1f; // 1 = gira igual que la nave, negativo = sentido contrario
    public float rollSmoothSpeed = 10f;

    [Header("Margen de seguridad en pantalla")]
    [Range(0.05f, 0.4f)] public float margenBordeX = 0.16f; // 0.16 = la nave nunca pasa del 16% del borde izquierdo/derecho
    [Range(0.05f, 0.4f)] public float margenBordeY = 0.16f; // 0.16 = la nave nunca pasa del 16% del borde superior/inferior

    private float velocityX = 0f;
    private float velocityY = 0f;
    private Camera cam;

    private float currentRoll = 0f;
    private float lastShipRoll = 0f;

    private bool congelada = false;
    private Vector3 posCongelada;
    private Quaternion baseRotCongelada;

    void Start()
    {
        cam = GetComponent<Camera>();

        if (moveShip == null && player != null)
            moveShip = player.GetComponent<MoveShip>();

        if (shipModel == null && moveShip != null)
            shipModel = moveShip.shipModel;
    }

    void LateUpdate()
    {
        if (player == null && followTarget == null) return;

        bool caidaCompleta = moveShip != null && moveShip.CaidaCompletada;

        if (!caidaCompleta)
            congelada = false; // por si la nave revive sin recargar la escena

        if (caidaCompleta && !congelada)
        {
            congelada = true;
            posCongelada = transform.position;
            baseRotCongelada = followTarget != null
                ? followTarget.rotation
                : transform.rotation * Quaternion.Euler(0f, 0f, -currentRoll);

            // Última lectura del roll de la nave para quedarse en el ángulo final exacto
            if (shipModel != null)
                lastShipRoll = Mathf.DeltaAngle(0f, shipModel.localEulerAngles.z);
        }

        if (congelada)
        {
            // La posición no cambia; el giro termina de suavizarse hasta el ángulo final y ahí se queda
            currentRoll = Mathf.LerpAngle(currentRoll, lastShipRoll * rollFollowFactor, rollSmoothSpeed * Time.deltaTime);
            transform.position = posCongelada;
            transform.rotation = baseRotCongelada * Quaternion.Euler(0f, 0f, currentRoll);
            return;
        }

        Transform objetivo = player != null ? player : followTarget;

        float centroRailX = followTarget != null ? followTarget.position.x : 0f;
        float centroRailY = followTarget != null ? followTarget.position.y : 1.67f;

        float targetX = Mathf.Lerp(centroRailX, objetivo.position.x, followFactorX);
        float targetY = Mathf.Lerp(centroRailY, objetivo.position.y, followFactorY);
        targetY = Mathf.Max(minCameraY, targetY);

        float smoothX = Mathf.SmoothDamp(transform.position.x, targetX, ref velocityX, smoothTimeX);
        float smoothY = Mathf.SmoothDamp(transform.position.y, targetY, ref velocityY, smoothTimeY);

        // Impide que la nave salga de los márgenes visibles de la cámara en cualquier resolución
        if (cam != null)
        {
            Vector3 centro = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, followDistance));
            Vector3 bordeX = cam.ViewportToWorldPoint(new Vector3(margenBordeX, 0.5f, followDistance));
            Vector3 bordeY = cam.ViewportToWorldPoint(new Vector3(0.5f, margenBordeY, followDistance));

            float maxDesfaseX = Vector3.Distance(centro, bordeX);
            float maxDesfaseY = Vector3.Distance(centro, bordeY);

            smoothX = Mathf.Clamp(smoothX, objetivo.position.x - maxDesfaseX, objetivo.position.x + maxDesfaseX);
            smoothY = Mathf.Clamp(smoothY, objetivo.position.y - maxDesfaseY, objetivo.position.y + maxDesfaseY);
        }

        float targetZ = objetivo.position.z - followDistance;
        transform.position = new Vector3(smoothX, smoothY, targetZ);

        Quaternion baseRot = followTarget != null ? followTarget.rotation : transform.rotation;

        bool haciendoBarrelRoll = moveShip != null && moveShip.isRolling;

        if (shipModel != null && !haciendoBarrelRoll)
        {
            // localEulerAngles.z va de 0 a 360, lo pasamos a -180..180 para que no dé saltos
            lastShipRoll = Mathf.DeltaAngle(0f, shipModel.localEulerAngles.z);
        }
        // Durante el barrel roll se mantiene el último valor (la cámara no gira con él)

        currentRoll = Mathf.LerpAngle(currentRoll, lastShipRoll * rollFollowFactor, rollSmoothSpeed * Time.deltaTime);
        transform.rotation = baseRot * Quaternion.Euler(0f, 0f, currentRoll);

        //Debug.Log($"moveShip: {moveShip != null}, shipModel: {shipModel != null}, roll nave: {lastShipRoll}, roll cámara: {currentRoll}");
    }
}