using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MenuButtonHoverAudio : MonoBehaviour, IPointerEnterHandler
{
    public MainMenuController menuController;
    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        if (menuController == null)
        {
            menuController = FindFirstObjectByType<MainMenuController>();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        if (menuController != null)
        {
            menuController.ReproducirHover();
        }
    }
}