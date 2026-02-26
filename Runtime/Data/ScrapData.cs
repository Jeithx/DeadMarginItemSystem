using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewScrap", menuName = "Items/Scrap Data")]
    public class ScrapData : ItemData
    {
        [Header("Scrap Economy")]
        public int MinRawPrice;
        public int MaxRawPrice;

        // Ayrıştırıldığında hangi mineralleri verir?
        public MineralYield[] MineralYields;

        [Header("Special Flags")]
        // Yıldırım düşme riski
        public bool IsConductive;

        // True ise bu scrap özel bir crafting malzemesidir (Füzyon Scrap gibi)
        // Mağazadan satın alınamaz, görev ödülü veya rastgele bulunur
        public bool IsSpecialCraftingMaterial;
    }

    [System.Serializable]
    public class MineralYield
    {
        public MineralType MineralType;
        [Tooltip("Ayrıştırma sonucu kazanılacak gram miktarı")]
        public float YieldGrams;
    }
}