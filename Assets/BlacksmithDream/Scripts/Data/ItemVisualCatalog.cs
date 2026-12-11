using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithDream.Data
{
    [Serializable]
    public class ItemVisualEntry
    {
        public int itemIdx;
        public GameObject prefab;
    }

    [CreateAssetMenu(fileName = "ItemVisualCatalog", menuName = "BlacksmithDream/Item Visual Catalog")]
    public class ItemVisualCatalog : ScriptableObject
    {
        [SerializeField] private List<ItemVisualEntry> entries = new List<ItemVisualEntry>();

        private Dictionary<int, GameObject> _lookup;

        public IReadOnlyList<ItemVisualEntry> Entries => entries;

        public void SetEntries(List<ItemVisualEntry> newEntries)
        {
            entries = newEntries ?? new List<ItemVisualEntry>();
            _lookup = null;
        }

        public GameObject GetPrefab(int itemIdx)
        {
            EnsureLookup();
            _lookup.TryGetValue(itemIdx, out var prefab);
            return prefab;
        }

        private void EnsureLookup()
        {
            if (_lookup != null) return;
            _lookup = new Dictionary<int, GameObject>();
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e != null && e.prefab != null)
                    _lookup[e.itemIdx] = e.prefab;
            }
        }

        private void OnValidate()
        {
            _lookup = null;
        }
    }
}
