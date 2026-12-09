using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BackpackSlotView : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [SerializeField] Image iconImage;
    [SerializeField] TMP_Text countText;

    BackpackUIController owner;
    int slotIndex;

    public void Bind(BackpackUIController controller, int index)
    {
        owner = controller;
        slotIndex = index;
    }

    public void SetStack(Inventory.ItemStack stack)
    {
        if (stack == null || stack.item == null || stack.count <= 0)
        {
            if (iconImage != null)
                iconImage.enabled = false;
            if (countText != null)
                countText.enabled = false;
            return;
        }

        if (iconImage != null)
        {
            iconImage.sprite = stack.item.icon;
            iconImage.enabled = stack.item.icon != null;
        }

        if (countText != null)
        {
            bool showCount = stack.count > 1;
            countText.enabled = showCount;
            if (showCount)
                countText.text = stack.count.ToString();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        owner?.HandleSlotPointerEnter(slotIndex);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        owner?.HandleSlotPointerClick(slotIndex);
    }
}
