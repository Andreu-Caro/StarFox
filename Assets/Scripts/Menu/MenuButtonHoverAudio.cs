using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MenuButtonHoverAudio : MonoBehaviour, IPointerEnterHandler
{
    public MainMenuController menuController;
    public GameFlowController gameFlowController;
    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        if (menuController == null && gameFlowController == null)
        {
            menuController = FindFirstObjectByType<MainMenuController>();
            if (menuController == null)
                gameFlowController = FindFirstObjectByType<GameFlowController>();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        if (menuController != null)
            menuController.ReproducirHover();
        else if (gameFlowController != null)
            gameFlowController.ReproducirHover();
    }
}