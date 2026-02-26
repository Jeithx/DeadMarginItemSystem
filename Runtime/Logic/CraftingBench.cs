using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using Items.Runtime.Network;
using System.Collections.Generic;

namespace Items.Runtime.Logic
{
    /// <summary>
    /// Garajdaki tek crafting tezgahını temsil eder.
    /// Üç operasyon destekler:
    ///   1. Upgrade   — Eşyayı bir üst forma dönüştürür
    ///   2. Combine   — İki eşyayı birleştirir (Bot kombine vb.)
    ///   3. MaterialConversion — Ham madde dönüştürür (Plastik → İplik)
    ///
    /// Görev sırasında kullanılamaz; sadece garaj dönüşlerinde aktiftir.
    /// </summary>
    public class CraftingBench : NetworkBehaviour
    {
        [Header("Database")]
        [SerializeField] private ItemDatabase _itemDatabase;
        
        [Header("Recipes")]
        [SerializeField] private List<UpgradeRecipeData> _recipes;

        [Header("Garage Lock")]
        // Görev sırasında tezgah kitlenir
        [SerializeField] private bool _isLockedDuringMission = true;

        // Dışarıdan görev sistemi bu flag'i set eder
        public bool IsMissionActive { get; set; }

        // Yeni eşya spawn edildiğinde dışarıya bildirir (UI ve envanter için)
        public event System.Action<string> OnCraftingCompleted;

        // ── PUBLIC API ────────────────────────────────────────────────────────

        /// <summary>
        /// Tek eşya ile upgrade işlemi.
        /// Gerekli mineraller mineral deposundan otomatik düşülür.
        /// </summary>
        public bool TryUpgrade(
            NetworkItem inputItem,
            MineralInventory mineralInventory,
            out string resultItemID)
        {
            resultItemID = null;

            if (!CanUseBench()) return false;

            UpgradeRecipeData recipe = FindRecipe(
                CraftingOperationType.Upgrade,
                inputItem.Data.ID,
                null
            );

            if (recipe == null)
            {
                Debug.Log($"{inputItem.Data.Name} için upgrade tarifi bulunamadı.");
                return false;
            }

            // Özel scrap kontrolü (Ray-Gun gibi)
            if (recipe.RequiresSpecificScrap)
            {
                Debug.LogWarning("Özel scrap gerekiyor — kontrol henüz implemente edilmedi.");
                return false;
            }

            if (!mineralInventory.HasEnough(recipe.RequiredMinerals))
            {
                Debug.Log("Yeterli mineral yok.");
                return false;
            }

            // Mineralleri düş
            mineralInventory.Consume(recipe.RequiredMinerals);

            // Eski eşyayı yok et
            inputItem.NetworkObject.Despawn();

            resultItemID = recipe.OutputItemID;

            Debug.Log($"<color=green>UPGRADE: → {recipe.OutputItemID}</color>");
            SpawnOutputItem(recipe.OutputItemID);
            OnCraftingCompleted?.Invoke(resultItemID);
            return true;
        }

        /// <summary>
        /// İki eşyayı birleştirme işlemi (Bot kombine vb.)
        /// </summary>
        public bool TryCombine(
            NetworkItem itemA,
            NetworkItem itemB,
            MineralInventory mineralInventory,
            out string resultItemID)
        {
            resultItemID = null;

            if (!CanUseBench()) return false;

            // Bot birleştirme kısıtı: Combine edilmiş bot tekrar birleştirilemez
            if (itemA.Data is BotData botA && botA.IsCombined)
            {
                Debug.Log($"{botA.Name} zaten birleştirilmiş, tekrar birleştirilemez.");
                return false;
            }
            if (itemB.Data is BotData botB && botB.IsCombined)
            {
                Debug.Log($"{botB.Name} zaten birleştirilmiş, tekrar birleştirilemez.");
                return false;
            }

            UpgradeRecipeData recipe = FindRecipe(
                CraftingOperationType.Combine,
                itemA.Data.ID,
                itemB.Data.ID
            );

            if (recipe == null)
            {
                Debug.Log($"{itemA.Data.Name} + {itemB.Data.Name} için birleştirme tarifi bulunamadı.");
                return false;
            }

            if (!mineralInventory.HasEnough(recipe.RequiredMinerals))
            {
                Debug.Log("Yeterli mineral yok.");
                return false;
            }

            mineralInventory.Consume(recipe.RequiredMinerals);

            itemA.NetworkObject.Despawn();
            itemB.NetworkObject.Despawn();

            resultItemID = recipe.OutputItemID;

            Debug.Log($"<color=green>BİRLEŞTİRME: {itemA.Data.Name} + {itemB.Data.Name} → {resultItemID}</color>");
            SpawnOutputItem(recipe.OutputItemID);
            OnCraftingCompleted?.Invoke(resultItemID);
            return true;
        }

        /// <summary>
        /// Ham madde dönüştürme (Plastik → İplik gibi)
        /// </summary>
        public bool TryConvertMaterial(
            NetworkItem rawMaterialItem,
            MineralInventory mineralInventory,
            out string resultItemID)
        {
            resultItemID = null;

            if (!CanUseBench()) return false;

            if (rawMaterialItem.Data is not MineralData mineralData)
            {
                Debug.Log($"{rawMaterialItem.Data.Name} bir ham madde değil.");
                return false;
            }

            if (!mineralData.IsRawMaterial)
            {
                Debug.Log($"{mineralData.Name} dönüştürülemeyen bir mineral.");
                return false;
            }

            UpgradeRecipeData recipe = FindRecipe(
                CraftingOperationType.MaterialConversion,
                rawMaterialItem.Data.ID,
                null
            );

            if (recipe == null)
            {
                Debug.Log($"{rawMaterialItem.Data.Name} için dönüştürme tarifi bulunamadı.");
                return false;
            }

            // Ham maddeyi yok et, çıktı mineralini depoya ekle
            float yieldGrams = mineralData.ConversionYieldGrams;
            mineralInventory.Add(mineralData.ConvertsToType, yieldGrams);

            rawMaterialItem.NetworkObject.Despawn();

            resultItemID = recipe.OutputItemID;

            Debug.Log($"<color=cyan>DÖNÜŞÜM: {mineralData.Name} → " +
                      $"{yieldGrams}gr {mineralData.ConvertsToType}</color>");
            SpawnOutputItem(recipe.OutputItemID);
            OnCraftingCompleted?.Invoke(resultItemID);
            return true;
        }

        // ── PRIVATE ───────────────────────────────────────────────────────────

        private bool CanUseBench()
        {
            if (!IsServer) return false;

            if (_isLockedDuringMission && IsMissionActive)
            {
                Debug.Log("Crafting tezgahı görev sırasında kullanılamaz.");
                return false;
            }
            return true;
        }
        
        private void SpawnOutputItem(string outputItemID)
        {
            if (_itemDatabase == null) return;
            if (!_itemDatabase.TryGet(outputItemID, out ItemData outputData)) return;

            if (outputData.NetworkPrefab == null)
            {
                Debug.LogWarning($"CraftingBench: {outputData.Name} için NetworkPrefab tanımlı değil.");
                return;
            }

            // Tezgahın önünde spawn et
            Vector3 spawnPos = transform.position + transform.forward * 1.2f;
            GameObject spawned = Instantiate(outputData.NetworkPrefab, spawnPos, Quaternion.identity);

            if (spawned.TryGetComponent(out NetworkObject netObj))
                netObj.Spawn();

            Debug.Log($"<color=green>SPAWN: {outputData.Name} tezgah önünde oluşturuldu.</color>");
        }

        private UpgradeRecipeData FindRecipe(
            CraftingOperationType opType,
            string idA,
            string idB)
        {
            foreach (UpgradeRecipeData recipe in _recipes)
            {
                if (recipe.OperationType != opType) continue;

                bool matchA = recipe.InputItemID_A == idA;

                // Combine için sıra fark etmez (A+B = B+A)
                bool matchB = opType == CraftingOperationType.Combine
                    ? (recipe.InputItemID_B == idB || recipe.InputItemID_B == idA &&
                       recipe.InputItemID_A == idB)
                    : true;

                if (matchA && matchB) return recipe;
            }
            return null;
        }
    }
}