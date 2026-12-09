using UnityEngine;
using UnityEngine.EventSystems;

public class MenuButtonItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    MenuButtonGroup owner;
    int index;

    public void Bind(MenuButtonGroup group, int buttonIndex)
    {
        owner = group;
        index = buttonIndex;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        owner?.HandlePointerEnter(index);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        owner?.HandlePointerClick(index);
    }
}
