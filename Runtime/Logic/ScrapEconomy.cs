using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using Items.Runtime.Network;

namespace Items.Runtime.Logic
{
    /// <summary>
    /// Scrap eşyalarının iki farklı değerlendirme yolunu yönetir:
    /// 1. Sat → Anlık para
    /// 2. Ayrıştır → Mineral gram'ına çevir (Scrap yok olur)
    /// 
    /// Garaj dönüşlerinde çağrılır. Görev sırasında kullanılamaz.
    /// </summary>
    public class ScrapEconomy : NetworkBehaviour
    {
        // Dışarıdan para sistemine bağlanacak event
        public event System.Action<int> OnMoneyEarned;

        // Dışarıdan mineral deposuna bağlanacak event
        // MineralType ve kazanılan gram miktarı
        public event System.Action<MineralType, float> OnMineralYielded;

        // ── PUBLIC API ────────────────────────────────────────────────────────

        /// <summary>
        /// Scrap'i satar. Anlık para kazandırır, scrap yok edilir.
        /// </summary>
        public void SellScrap(NetworkItem scrapItem)
        {
            if (!IsServer) return;
            if (!ValidateScrap(scrapItem, out ScrapData scrapData)) return;

            int sellValue = scrapItem.State.Value.ScrapValue;

            OnMoneyEarned?.Invoke(sellValue);
            Debug.Log($"<color=yellow>SATIŞ: {scrapData.Name} → {sellValue}$</color>");

            scrapItem.NetworkObject.Despawn();
        }

        /// <summary>
        /// Scrap'i ayrıştırır. İçindeki mineralleri gram olarak verir, scrap yok edilir.
        /// Sat seçeneğine göre anlık para getirisi düşüktür ama
        /// nadir upgrade'ler için stratejik tercih.
        /// </summary>
        public void DisassembleScrap(NetworkItem scrapItem)
        {
            if (!IsServer) return;
            if (!ValidateScrap(scrapItem, out ScrapData scrapData)) return;

            if (scrapData.MineralYields == null || scrapData.MineralYields.Length == 0)
            {
                Debug.LogWarning($"{scrapData.Name} için MineralYields tanımlanmamış!");
                return;
            }

            foreach (MineralYield yield in scrapData.MineralYields)
            {
                OnMineralYielded?.Invoke(yield.MineralType, yield.YieldGrams);
                Debug.Log($"<color=cyan>AYRIŞMA: {scrapData.Name} → " +
                          $"{yield.YieldGrams}gr {yield.MineralType}</color>");
            }

            scrapItem.NetworkObject.Despawn();
        }

        /// <summary>
        /// Scrap'in iki seçeneğinin değerini karşılaştırmalı döner.
        /// UI'ın karar ekranında göstermek için kullanılır.
        /// </summary>
        public ScrapValuePreview GetValuePreview(NetworkItem scrapItem)
        {
            if (!ValidateScrap(scrapItem, out ScrapData scrapData))
                return new ScrapValuePreview();

            return new ScrapValuePreview
            {
                ItemName    = scrapData.Name,
                SellValue   = scrapItem.State.Value.ScrapValue,
                MineralYields = scrapData.MineralYields
            };
        }

        // ── PRIVATE ───────────────────────────────────────────────────────────

        private bool ValidateScrap(NetworkItem item, out ScrapData scrapData)
        {
            scrapData = null;

            if (item == null)
            {
                Debug.LogWarning("ScrapEconomy: Item null.");
                return false;
            }
            

            if (item.Data is not ScrapData data)
            {
                Debug.LogWarning($"{item.Data.Name} bir Scrap değil.");
                return false;
            }

            scrapData = data;
            return true;
        }
    }

    // ── ÖNIZLEME YAPISI (UI için) ─────────────────────────────────────────────
    public struct ScrapValuePreview
    {
        public string ItemName;
        public int SellValue;
        public MineralYield[] MineralYields;
    }
}