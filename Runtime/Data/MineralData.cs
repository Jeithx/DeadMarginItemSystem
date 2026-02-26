using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewMineral", menuName = "Items/Mineral Data")]
    public class MineralData : ItemData
    {
        [Header("Mineral")]
        public MineralType MineralType;

        // True ise bu ham maddedir, önce tezgahta dönüştürülmesi gerekir.
        // Plastik bu şekilde işaretlenir, direkt crafting'de kullanılamaz.
        public bool IsRawMaterial;

        // Ham madde ise hangi minerale dönüşür?
        public MineralType ConvertsToType;

        // Ham maddeden dönüşüm oranı.
        // Örnek: 1 adet Plastik → 10 gram İplik
        public float ConversionYieldGrams;
    }
}