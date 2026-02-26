using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using Items.Runtime.Network;
using Items.Runtime.Player;
using System.Collections.Generic;

namespace Items.Runtime.Logic
{
    /// <summary>
    /// Garajdaki şarj istasyonu.
    /// IChargeable interface'ini implemente eden tüm eşyaları şarj eder.
    ///
    /// Şarj edilebilen eşyalar (HasBattery = true):
    ///   - Gelişmiş Defib (sırt tipi)
    ///   - Fener / Gelişmiş Fener
    ///   - Gece Görüş Gözlüğü Modülü
    ///   - Fener Kask Modülü
    ///
    /// Görev sırasında kullanılamaz; sadece garaj dönüşlerinde aktiftir.
    /// Şarj anlık olarak gerçekleşir (oynanış akıcılığı için bekleme yok).
    /// </summary>
    public class ChargeStation : NetworkBehaviour
    {
        [Header("Garage Lock")]
        [SerializeField] private bool _isLockedDuringMission = true;
        public bool IsMissionActive { get; set; }

        [Header("Charge Settings")]
        // Anlık tam şarj mı, yoksa kademeli mi?
        // GDD'de bekleme süresi tanımlanmadığından varsayılan anlık tam şarj.
        [SerializeField] private bool _instantFullCharge = true;
        [SerializeField] private float _chargeRatePerSecond = 50f; // Kademeli mod için

        // Şarj tamamlandığında UI bilgilendirmesi için
        public event System.Action<string, float> OnItemCharged; // itemName, newCharge

        // ── PUBLIC API ────────────────────────────────────────────────────────

        /// <summary>
        /// Tek bir eşyayı şarj eder.
        /// PlayerInteraction veya UI tarafından çağrılır.
        /// </summary>
        public void ChargeItem(NetworkItem item)
        {
            if (!CanUseStation()) return;
            if (!ValidateChargeable(item, out IChargeable chargeable)) return;

            ChargeItemInternal(item, chargeable);
        }

        /// <summary>
        /// Oyuncunun tüm pilli eşyalarını tek seferde şarj eder.
        /// Garaj dönüşünde otomatik çağrılabilir.
        /// </summary>
        public void ChargeAllItems(PlayerInventoryManager inventory)
        {
            if (!CanUseStation()) return;
            if (inventory == null) return;

            List<NetworkItem> chargeableItems = CollectChargeableItems(inventory);

            if (chargeableItems.Count == 0)
            {
                Debug.Log("Şarj edilecek pilli eşya yok.");
                return;
            }

            foreach (NetworkItem item in chargeableItems)
            {
                if (ValidateChargeable(item, out IChargeable chargeable))
                    ChargeItemInternal(item, chargeable);
            }

            Debug.Log($"<color=green>ŞARJ İSTASYONU: " +
                      $"{chargeableItems.Count} eşya şarj edildi.</color>");
        }

        // ── PRIVATE ───────────────────────────────────────────────────────────

        private void ChargeItemInternal(NetworkItem item, IChargeable chargeable)
        {
            if (chargeable.IsFullyCharged)
            {
                Debug.Log($"{item.Data.Name} zaten tam dolu.");
                return;
            }

            if (_instantFullCharge)
            {
                // Anlık tam şarj
                float needed = chargeable.MaxCharge - chargeable.CurrentCharge;
                chargeable.Charge(needed);

                Debug.Log($"<color=green>ŞARJ: {item.Data.Name} → " +
                          $"{chargeable.CurrentCharge}/{chargeable.MaxCharge}</color>");

                OnItemCharged?.Invoke(item.Data.Name, chargeable.CurrentCharge);
            }
            else
            {
                // Kademeli şarj — her frame çağrılmak yerine Coroutine ile yapılır
                StartCoroutine(ChargeGradually(item, chargeable));
            }
        }

        private System.Collections.IEnumerator ChargeGradually(
            NetworkItem item,
            IChargeable chargeable)
        {
            while (!chargeable.IsFullyCharged)
            {
                chargeable.Charge(_chargeRatePerSecond * Time.deltaTime);
                OnItemCharged?.Invoke(item.Data.Name, chargeable.CurrentCharge);
                yield return null;
            }

            Debug.Log($"<color=green>ŞARJ TAMAMLANDI: {item.Data.Name}</color>");
            OnItemCharged?.Invoke(item.Data.Name, chargeable.MaxCharge);
        }

        /// <summary>
        /// Oyuncunun envanterindeki tüm IChargeable eşyaları toplar.
        /// Handbar, vücut slotları ve çanta taranır.
        /// </summary>
        private List<NetworkItem> CollectChargeableItems(PlayerInventoryManager inventory)
        {
            var result = new List<NetworkItem>();

            // Handbar
            foreach (NetworkItem item in inventory.GetHandbarSlots())
            {
                if (item != null && item.Data.HasBattery)
                    result.Add(item);
            }

            // Vücut slotları
            AddIfChargeable(inventory.GetHeadSlot(),     result);
            AddIfChargeable(inventory.GetBackSlot(),     result);
            AddIfChargeable(inventory.GetFootSlot(),     result);
            AddIfChargeable(inventory.GetBackpackSlot(), result);
            AddIfChargeable(inventory.GetHelmetModule(), result);

            return result;
        }

        private void AddIfChargeable(NetworkItem item, List<NetworkItem> list)
        {
            if (item != null && item.Data.HasBattery)
                list.Add(item);
        }

        private bool ValidateChargeable(NetworkItem item, out IChargeable chargeable)
        {
            chargeable = null;

            if (item == null)
            {
                Debug.LogWarning("ChargeStation: Item null.");
                return false;
            }

            if (!item.Data.HasBattery)
            {
                Debug.Log($"{item.Data.Name} pil içermiyor.");
                return false;
            }

            // NetworkItem zaten IChargeable implemente ediyor
            chargeable = item as IChargeable;

            if (chargeable == null)
            {
                Debug.LogWarning($"{item.Data.Name} IChargeable değil.");
                return false;
            }

            return true;
        }

        private bool CanUseStation()
        {
            if (!IsServer) return false;

            if (_isLockedDuringMission && IsMissionActive)
            {
                Debug.Log("Şarj istasyonu görev sırasında kullanılamaz.");
                return false;
            }

            return true;
        }
    }
}