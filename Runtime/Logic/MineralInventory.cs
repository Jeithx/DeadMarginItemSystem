using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using System.Collections.Generic;

namespace Items.Runtime.Logic
{
    /// <summary>
    /// Oyuncunun mineral deposunu yönetir.
    /// Gram cinsinden depolama yapar.
    /// Garaj bazlı sistemdir; tüm oyuncular ortak depoyu kullanır.
    /// </summary>
    public class MineralInventory : NetworkBehaviour
    {
        // Her mineral tipi için gram miktarı
        // NetworkVariable kullanamayız Dictionary için, manuel sync yapıyoruz
        private Dictionary<MineralType, float> _stock = new();

        // UI güncellemesi için event
        public event System.Action<MineralType, float> OnStockChanged;

        // ── PUBLIC API ────────────────────────────────────────────────────────

        public float GetStock(MineralType type)
        {
            return _stock.TryGetValue(type, out float amount) ? amount : 0f;
        }

        public void Add(MineralType type, float grams)
        {
            if (!IsServer) return;

            if (!_stock.ContainsKey(type))
                _stock[type] = 0f;

            _stock[type] += grams;

            Debug.Log($"<color=cyan>MİNERAL EKLENDI: +{grams}gr {type} " +
                      $"(Toplam: {_stock[type]}gr)</color>");

            OnStockChanged?.Invoke(type, _stock[type]);
            SyncStockRpc(type, _stock[type]);
        }

        public bool HasEnough(MineralCost[] costs)
        {
            if (costs == null) return true;

            foreach (MineralCost cost in costs)
            {
                if (GetStock(cost.MineralType) < cost.RequiredGrams)
                    return false;
            }
            return true;
        }

        public void Consume(MineralCost[] costs)
        {
            if (!IsServer || costs == null) return;

            foreach (MineralCost cost in costs)
            {
                if (!_stock.ContainsKey(cost.MineralType)) continue;

                _stock[cost.MineralType] =
                    Mathf.Max(0f, _stock[cost.MineralType] - cost.RequiredGrams);

                Debug.Log($"<color=orange>MİNERAL HARCANDI: -{cost.RequiredGrams}gr " +
                          $"{cost.MineralType} (Kalan: {_stock[cost.MineralType]}gr)</color>");

                OnStockChanged?.Invoke(cost.MineralType, _stock[cost.MineralType]);
                SyncStockRpc(cost.MineralType, _stock[cost.MineralType]);
            }
        }

        // ── NETWORK SYNC ──────────────────────────────────────────────────────
        // Sunucu stok değiştiğinde tüm clientlara bildirir

        [Rpc(SendTo.Everyone)]
        private void SyncStockRpc(MineralType type, float newAmount)
        {
            if (IsServer) return; // Sunucu zaten güncelledi

            if (!_stock.ContainsKey(type))
                _stock[type] = 0f;

            _stock[type] = newAmount;
            OnStockChanged?.Invoke(type, newAmount);
        }
    }
}