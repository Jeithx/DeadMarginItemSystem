using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewItem", menuName = "Items/Base Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("Identity")]
        public string ID;
        public string Name;
        public Sprite Icon;
        public GameObject NetworkPrefab;

        [Header("Classification")]
        public ItemCategory Category;
        public ItemSlotType SlotType;
        public RarityTier Rarity;

        [Header("Inventory Logic")]
        public Vector2Int GridSize = new Vector2Int(1, 1);
        public float BaseWeight;

        [Header("Upgrade")]
        public bool CanBeUpgraded;
        public bool IsStandalone;

        [Header("Durability / Battery")]
        public bool HasBattery;
        public float MaxBattery = 100f;

        [Tooltip("Saniyede tüketilen pil miktarı. 100 / bu değer = kaç saniyede biter.\n" +
                 "Varsayılan 0.333 = 5 dakika (300 saniye)")]
        public float BatteryDrainPerSecond = 0.333f;

        [Header("Uses")]
        public bool HasLimitedUses;
        public int MaxUses = 1;

        [Header("Co-op Mechanics")]
        public bool IsHeavyObject;
        public Vector3 SecondHandGripOffset = new Vector3(0, 0, -1.0f);
    }
}