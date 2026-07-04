using System;
using System.Collections.Generic;

namespace StockFarm
{
    /// <summary>
    /// A single stackable inventory entry. Items stack by (category, cropId).
    /// </summary>
    [System.Serializable]
    public class ItemStack
    {
        public ItemCategory category;
        public string cropId;
        public int count;

        // Parameterless ctor for JsonUtility deserialization.
        public ItemStack() { }

        public ItemStack(ItemCategory category, string cropId, int count)
        {
            this.category = category;
            this.cropId = cropId;
            this.count = count;
        }

        /// <summary>Stable dictionary key, e.g. "Seed:wheat" or "Crop:tomato".</summary>
        public string Key => MakeKey(category, cropId);

        public static string MakeKey(ItemCategory category, string cropId) => $"{category}:{cropId}";
    }

    /// <summary>
    /// Player inventory: stackable seeds and harvested crops plus currency.
    /// Tools are always available and tracked by <see cref="ToolManager"/>,
    /// not here. Fires events so the UI can refresh reactively.
    /// </summary>
    public class InventorySystem
    {
        // Keyed by ItemStack.Key for O(1) stacking lookups.
        private readonly Dictionary<string, ItemStack> _stacks = new();

        private int _money;

        public int Money => _money;

        /// <summary>Raised whenever item counts change.</summary>
        public event Action OnInventoryChanged;
        /// <summary>Raised whenever money changes. Argument is the new balance.</summary>
        public event Action<int> OnMoneyChanged;

        public InventorySystem(int startingMoney)
        {
            _money = startingMoney;
        }

        // ---- Currency --------------------------------------------------
        public bool CanAfford(int amount) => _money >= amount;

        public void AddMoney(int amount)
        {
            _money += amount;
            OnMoneyChanged?.Invoke(_money);
        }

        /// <summary>Spend money. Returns false (and changes nothing) if too poor.</summary>
        public bool SpendMoney(int amount)
        {
            if (amount < 0 || _money < amount) return false;
            _money -= amount;
            OnMoneyChanged?.Invoke(_money);
            return true;
        }

        public void SetMoney(int amount)
        {
            _money = amount;
            OnMoneyChanged?.Invoke(_money);
        }

        // ---- Items -----------------------------------------------------
        public void AddItem(ItemCategory category, string cropId, int count)
        {
            if (count <= 0) return;
            string key = ItemStack.MakeKey(category, cropId);
            if (_stacks.TryGetValue(key, out var stack))
                stack.count += count;
            else
                _stacks[key] = new ItemStack(category, cropId, count);
            OnInventoryChanged?.Invoke();
        }

        /// <summary>Remove items. Returns false if there aren't enough.</summary>
        public bool RemoveItem(ItemCategory category, string cropId, int count)
        {
            if (count <= 0) return true;
            string key = ItemStack.MakeKey(category, cropId);
            if (!_stacks.TryGetValue(key, out var stack) || stack.count < count)
                return false;

            stack.count -= count;
            if (stack.count <= 0)
                _stacks.Remove(key);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public int GetCount(ItemCategory category, string cropId)
        {
            string key = ItemStack.MakeKey(category, cropId);
            return _stacks.TryGetValue(key, out var stack) ? stack.count : 0;
        }

        public bool HasItem(ItemCategory category, string cropId, int count = 1)
            => GetCount(category, cropId) >= count;

        /// <summary>Snapshot of all stacks (for UI rendering and saving).</summary>
        public IEnumerable<ItemStack> AllStacks => _stacks.Values;

        // ---- Save / Load helpers --------------------------------------
        public List<ItemStack> ToSaveList()
        {
            var list = new List<ItemStack>();
            foreach (var s in _stacks.Values)
                list.Add(new ItemStack(s.category, s.cropId, s.count));
            return list;
        }

        public void LoadFromSaveList(List<ItemStack> list)
        {
            _stacks.Clear();
            if (list != null)
            {
                foreach (var s in list)
                    _stacks[s.Key] = new ItemStack(s.category, s.cropId, s.count);
            }
            OnInventoryChanged?.Invoke();
        }
    }
}
