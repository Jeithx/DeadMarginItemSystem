using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewRecipe", menuName = "Items/Upgrade Recipe")]
    public class UpgradeRecipeData : ScriptableObject
    {
        [Header("Operation")]
        public CraftingOperationType OperationType;

        [Header("Inputs")]
        // Upgrade ve Combine için girdi eşya ID'leri
        public string InputItemID_A;
        // Combine işlemlerinde ikinci eşya (Bot birleştirme vb.)
        // Upgrade işleminde boş bırakılır.
        public string InputItemID_B;

        [Header("Mineral Cost")]
        public MineralCost[] RequiredMinerals;

        [Header("Special Scrap Requirement")]
        // Ray-Gun gibi belirli bir scrap gerektiren upgradeler için
        public bool RequiresSpecificScrap;
        public string RequiredScrapID;

        [Header("Output")]
        public string OutputItemID;

        [Header("Description")]
        [TextArea]
        public string RecipeDescription;
    }

    [System.Serializable]
    public class MineralCost
    {
        public MineralType MineralType;
        [Tooltip("Gram cinsinden gerekli miktar")]
        public float RequiredGrams;
    }
}