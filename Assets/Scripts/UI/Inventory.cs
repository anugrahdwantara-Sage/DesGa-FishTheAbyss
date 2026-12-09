using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Inventory
{
    [Serializable]
    public class ItemStack
    {
        public ItemData item;
        public int count;

        public ItemStack(ItemData item, int count)
        {
            this.item = item;
            this.count = count;
        }
    }

    [SerializeField, Min(1)] int capacityPerCategory = 20;

    readonly Dictionary<ItemCategory, List<ItemStack>> stacksByCategory = new Dictionary<ItemCategory, List<ItemStack>>
    {
        { ItemCategory.Items, new List<ItemStack>() },
        { ItemCategory.Fish, new List<ItemStack>() },
        { ItemCategory.Gear, new List<ItemStack>() },
        { ItemCategory.Keys, new List<ItemStack>() }
    };

    public int CapacityPerCategory => capacityPerCategory;

    public event Action OnChanged;

    public IReadOnlyList<ItemStack> GetStacks(ItemCategory category)
    {
        return stacksByCategory[category];
    }

    /// <summary>
    /// Adds up to <paramref name="count"/> of <paramref name="item"/> without sorting stacks.
    /// Returns the number of items that could NOT be added (0 means all added).
    /// </summary>
    public int TryAdd(ItemData item, int count)
    {
        if (item == null || count <= 0)
            return Mathf.Max(0, count);

        List<ItemStack> stacks = stacksByCategory[item.category];
        int maxStack = Mathf.Max(1, item.maxStack);
        int remaining = count;

        for (int i = 0; i < stacks.Count && remaining > 0; i++)
        {
            ItemStack stack = stacks[i];
            if (!IsSameItem(stack.item, item) || stack.count >= maxStack)
                continue;

            int space = maxStack - stack.count;
            int toAdd = Mathf.Min(space, remaining);
            stack.count += toAdd;
            remaining -= toAdd;
        }

        while (remaining > 0 && stacks.Count < capacityPerCategory)
        {
            int toAdd = Mathf.Min(maxStack, remaining);
            stacks.Add(new ItemStack(item, toAdd));
            remaining -= toAdd;
        }

        if (remaining < count)
            OnChanged?.Invoke();

        return remaining;
    }

    /// <summary>
    /// Removes up to <paramref name="count"/> of <paramref name="item"/>.
    /// Returns the number of items actually removed.
    /// </summary>
    public int Remove(ItemData item, int count)
    {
        if (item == null || count <= 0)
            return 0;

        List<ItemStack> stacks = stacksByCategory[item.category];
        int remaining = count;

        for (int i = stacks.Count - 1; i >= 0 && remaining > 0; i--)
        {
            ItemStack stack = stacks[i];
            if (!IsSameItem(stack.item, item))
                continue;

            int toRemove = Mathf.Min(stack.count, remaining);
            stack.count -= toRemove;
            remaining -= toRemove;
            if (stack.count <= 0)
                stacks.RemoveAt(i);
        }

        int removed = count - remaining;
        if (removed > 0)
            OnChanged?.Invoke();

        return removed;
    }

    public int GetCount(ItemData item)
    {
        if (item == null)
            return 0;

        List<ItemStack> stacks = stacksByCategory[item.category];
        int total = 0;
        for (int i = 0; i < stacks.Count; i++)
        {
            if (IsSameItem(stacks[i].item, item))
                total += stacks[i].count;
        }

        return total;
    }

    public void Clear()
    {
        foreach (List<ItemStack> stacks in stacksByCategory.Values)
            stacks.Clear();

        OnChanged?.Invoke();
    }

    static bool IsSameItem(ItemData a, ItemData b)
    {
        if (a == b)
            return true;
        if (a == null || b == null)
            return false;

        return !string.IsNullOrEmpty(a.id) && a.id == b.id;
    }
}
