using System;
using System.Collections.Generic;
using UnityEngine;

namespace FeelSandbox
{
    /// <summary>本局背包：固定格位，放满后无法继续拾取（制造"见好就收"的决策）</summary>
    public class RaidInventory : MonoBehaviour
    {
        public int capacity = 8;

        readonly List<LootItem> _items = new List<LootItem>();

        /// <summary>物品成功入包时触发（RaidDirector 订阅它做提示与音效）</summary>
        public event Action<LootItem> ItemAdded;

        public IReadOnlyList<LootItem> Items => _items;
        public int Count => _items.Count;
        public bool HasSpace => _items.Count < capacity;
        public bool IsFull => _items.Count >= capacity;

        public int TotalValue
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _items.Count; i++) sum += _items[i].Value;
                return sum;
            }
        }

        /// <summary>尝试放入一件物资，背包已满返回 false</summary>
        public bool Add(LootItem item)
        {
            if (_items.Count >= capacity) return false;
            _items.Add(item);
            ItemAdded?.Invoke(item);
            return true;
        }

        public void Clear()
        {
            _items.Clear();
        }
    }
}
