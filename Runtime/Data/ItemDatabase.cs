using UnityEngine;
using System.Collections.Generic;

namespace Items.Runtime.Data
{
    /// <summary>
    /// Tüm ItemData ScriptableObject'larını ID üzerinden lookup yapar.
    /// Singleton benzeri merkezi erişim noktası.
    ///
    /// Kullanım:
    ///   - CraftingBench output item spawn için
    ///   - PlayerInventoryManager ağırlık hesabı için
    ///   - Scrap Economy item bilgisi için
    /// </summary>
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Items/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField] private List<ItemData> _items = new();

        // Runtime lookup tablosu
        private Dictionary<string, ItemData> _lookup;

        // ── INIT ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Oyun başında bir kez çağrılır.
        /// GameManager veya Awake üzerinden tetiklenir.
        /// </summary>
        public void Initialize()
        {
            _lookup = new Dictionary<string, ItemData>();

            foreach (ItemData item in _items)
            {
                if (item == null) continue;

                if (string.IsNullOrEmpty(item.ID))
                {
                    Debug.LogWarning($"ItemDatabase: {item.Name} için ID tanımlanmamış, atlandı.");
                    continue;
                }

                if (_lookup.ContainsKey(item.ID))
                {
                    Debug.LogWarning($"ItemDatabase: {item.ID} ID'si zaten kayıtlı " +
                                     $"({_lookup[item.ID].Name}), {item.Name} atlandı.");
                    continue;
                }

                _lookup[item.ID] = item;
            }

            Debug.Log($"<color=white>ItemDatabase: {_lookup.Count} eşya yüklendi.</color>");
        }

        // ── PUBLIC API ────────────────────────────────────────────────────────

        public ItemData Get(string id)
        {
            EnsureInitialized();

            if (_lookup.TryGetValue(id, out ItemData data))
                return data;

            Debug.LogWarning($"ItemDatabase: '{id}' ID'li eşya bulunamadı.");
            return null;
        }

        public bool TryGet(string id, out ItemData data)
        {
            EnsureInitialized();
            return _lookup.TryGetValue(id, out data);
        }

        public T GetAs<T>(string id) where T : ItemData
        {
            ItemData data = Get(id);
            if (data is T typed) return typed;

            Debug.LogWarning($"ItemDatabase: '{id}' {typeof(T).Name} tipinde değil.");
            return null;
        }

        public bool Contains(string id)
        {
            EnsureInitialized();
            return _lookup.ContainsKey(id);
        }

        /// <summary>
        /// Belirli kategorideki tüm eşyaları döner.
        /// </summary>
        public List<ItemData> GetByCategory(ItemCategory category)
        {
            EnsureInitialized();

            var result = new List<ItemData>();
            foreach (var pair in _lookup)
            {
                if (pair.Value.Category == category)
                    result.Add(pair.Value);
            }
            return result;
        }

        /// <summary>
        /// Belirli slot tipindeki tüm eşyaları döner.
        /// </summary>
        public List<ItemData> GetBySlotType(ItemSlotType slotType)
        {
            EnsureInitialized();

            var result = new List<ItemData>();
            foreach (var pair in _lookup)
            {
                if (pair.Value.SlotType == slotType)
                    result.Add(pair.Value);
            }
            return result;
        }

        // ── EDITOR UTILITY ────────────────────────────────────────────────────

#if UNITY_EDITOR
        /// <summary>
        /// Editor'da tüm ItemData'ları projeden otomatik toplar.
        /// Inspector'da "Auto Collect" butonu ile tetiklenir.
        /// </summary>
        [ContextMenu("Auto Collect All Items")]
        public void AutoCollect()
        {
            _items.Clear();

            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ItemData");
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                ItemData item = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (item != null) _items.Add(item);
            }

            Debug.Log($"ItemDatabase: {_items.Count} eşya toplandı.");
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        // ── PRIVATE ───────────────────────────────────────────────────────────

        private void EnsureInitialized()
        {
            if (_lookup == null) Initialize();
        }
    }
}