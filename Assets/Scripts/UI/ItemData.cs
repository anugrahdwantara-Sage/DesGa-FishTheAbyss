using UnityEngine;

public enum ItemCategory
{
    Items = 0,
    Fish = 1,
    Gear = 2,
    Keys = 3
}

[CreateAssetMenu(menuName = "Fish The Abyss/Item Data", fileName = "NewItemData")]
public class ItemData : ScriptableObject
{
    public string id;
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    public ItemCategory category = ItemCategory.Items;
    public int maxStack = 99;

    void OnValidate()
    {
        if (category == ItemCategory.Gear || category == ItemCategory.Keys)
            maxStack = 1;
        else
            maxStack = Mathf.Max(1, maxStack);
    }
}
