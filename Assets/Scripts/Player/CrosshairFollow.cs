using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CrosshairFollow : MonoBehaviour
{
    public RectTransform crosshairOuter;
    public RectTransform crosshairInner;

    public float aimSpeed;
    public float targetDistance;

    public float pullTowardCenter;
    public Vector2 innerOffset = Vector2.zero;
    public float horizontalLagOffset;
    public float innerFollowSpeed;

    private Camera mainCamera;
    private Vector2 prevOuterPos;
    private bool hasPrevPos = false;

    // Estado de fijación durante la carga del disparo
    private bool fijandoObjetivoCarga = false;
    private Transform objetivoCargaActual = null;
    private Color colorCargaActual = Color.white;
    private float velocidadGiroCarga = 540f;
    private float anguloGiroCarga = 0f;
    private Color colorOriginalInner = Color.white;
    private bool tieneColorOriginal = false;

    void Start()
    {
        mainCamera = Camera.main;

        if (crosshairOuter != null) crosshairOuter.gameObject.SetActive(true);
        if (crosshairInner != null)
        {
            crosshairInner.gameObject.SetActive(true);
            Graphic g = crosshairInner.GetComponent<Graphic>();
            if (g != null)
            {
                colorOriginalInner = g.color;
                tieneColorOriginal = true;
            }
        }
    }

    public void FijarObjetivoCarga(Transform objetivo, Color colorNivel, float velocidadGiro = 540f)
    {
        fijandoObjetivoCarga = true;
        objetivoCargaActual = objetivo;
        colorCargaActual = colorNivel;
        velocidadGiroCarga = velocidadGiro;
    }

    public void LiberarObjetivoCarga()
    {
        fijandoObjetivoCarga = false;
        objetivoCargaActual = null;
        anguloGiroCarga = 0f;

        if (crosshairInner != null)
        {
            crosshairInner.localRotation = Quaternion.identity;
            if (tieneColorOriginal)
            {
                Graphic g = crosshairInner.GetComponent<Graphic>();
                if (g != null) g.color = colorOriginalInner;
            }
        }
    }

    void LateUpdate()
    {
        if (mainCamera == null || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        Vector3 mouseRayPoint = mainCamera.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, targetDistance));

        transform.position = Vector3.Lerp(transform.position, mouseRayPoint, Time.deltaTime * aimSpeed);

        if (crosshairOuter != null)
        {
            Vector3 screenPoint = mainCamera.WorldToScreenPoint(transform.position);

            if (screenPoint.z > 0f)
            {
                Vector2 outerPos = new Vector2(screenPoint.x, screenPoint.y);
                crosshairOuter.position = outerPos;
                if (crosshairInner != null)
                {
                    if (!hasPrevPos)
                    {
                        prevOuterPos = outerPos;
                        hasPrevPos = true;
                    }

                    float deltaX = outerPos.x - prevOuterPos.x;
                    prevOuterPos = outerPos;

                    if (fijandoObjetivoCarga && objetivoCargaActual != null && objetivoCargaActual.gameObject.activeInHierarchy)
                    {
                        Graphic g = crosshairInner.GetComponent<Graphic>();
                        if (g != null) g.color = colorCargaActual;

                        Vector3 targetScreen = mainCamera.WorldToScreenPoint(objetivoCargaActual.position);
                        if (targetScreen.z > 0f)
                        {
                            Vector2 targetPos = new Vector2(targetScreen.x, targetScreen.y);
                            Vector2 dir = targetPos - (Vector2)crosshairInner.position;
                            float anguloApuntar = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;

                            anguloGiroCarga += velocidadGiroCarga * Time.deltaTime;
                            Quaternion rotObjetivo = Quaternion.Euler(0f, 0f, anguloApuntar + anguloGiroCarga);

                            float speedCarga = innerFollowSpeed > 0f ? innerFollowSpeed * 1.4f : 14f;
                            crosshairInner.position = Vector2.Lerp(crosshairInner.position, targetPos, Time.deltaTime * speedCarga);
                            crosshairInner.localRotation = Quaternion.Slerp(crosshairInner.localRotation, rotObjetivo, Time.deltaTime * speedCarga);
                            return;
                        }
                    }

                    Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                    Vector2 baseInnerPos = Vector2.Lerp(outerPos, screenCenter, pullTowardCenter) + innerOffset;

                    float dynamicHorizontalShift = Mathf.Clamp(deltaX * 2.5f, -horizontalLagOffset, horizontalLagOffset);
                    Vector2 targetInnerPos = baseInnerPos + new Vector2(dynamicHorizontalShift, 0f);

                    float speed = innerFollowSpeed > 0f ? innerFollowSpeed : 10f;
                    crosshairInner.position = Vector2.Lerp(
                        crosshairInner.position,
                        targetInnerPos,
                        Time.deltaTime * speed
                    );
                }

            }
        }
    }
}