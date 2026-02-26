using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using Items.Runtime.Network;
using Items.Runtime.Player;

namespace Items.Runtime.Logic
{
    public class HelmetModuleManager : NetworkBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private ChargeStation _chargeStation;

        public event System.Action<HelmetModuleType, bool> OnModuleStateChanged;

        // ── UPDATE: PİL DRAIN ─────────────────────────────────────────────────

        private void Update()
        {
            if (!IsOwner || !IsServer) return;
            TickModuleBatteryDrain();
        }

        private void TickModuleBatteryDrain()
        {
            NetworkItem module = _inventory.GetHelmetModule();
            if (module == null || !module.Data.HasBattery) return;

            // Modül aktif değilse drain yapma
            // Aktiflik durumu OnModuleStateChanged event'i üzerinden takip ediliyor
            // Aktif ise drain uygula
            if (!_moduleActive) return;

            bool alive = module.ConsumeCharge(
                module.Data.BatteryDrainPerSecond * Time.deltaTime
            );

            if (!alive)
            {
                Debug.Log($"<color=red>PİL BITTI: {module.Data.Name}</color>");

                if (module.Data is HelmetModuleData moduleData)
                    OnModuleStateChanged?.Invoke(moduleData.ModuleType, false);

                _moduleActive = false;
            }
        }

        // Modülün aktif olup olmadığını takip eden flag
        private bool _moduleActive = false;

        // ── PUBLIC API ────────────────────────────────────────────────────────

        public bool TryAttachModule(NetworkItem moduleItem)
        {
            if (!IsOwner) return false;

            NetworkItem helmet = _inventory.GetHeadSlot();
            if (helmet == null)
            {
                Debug.Log("Modül takmak için kask takılmalı.");
                return false;
            }

            if (helmet.Data is not HelmetData)
            {
                Debug.Log("Takılı başlık modül desteklemiyor.");
                return false;
            }

            if (moduleItem.Data is not HelmetModuleData moduleData)
            {
                Debug.Log($"{moduleItem.Data.Name} bir kask modülü değil.");
                return false;
            }

            if (_inventory.GetHelmetModule() != null)
            {
                Debug.Log("Kask modül slotu dolu. Önce mevcut modülü çıkar.");
                return false;
            }

            bool success = _inventory.TryEquipHelmetModule(moduleItem);
            if (!success) return false;

            OnModuleStateChanged?.Invoke(moduleData.ModuleType, true);
            Debug.Log($"<color=cyan>KASK MODÜL TAKILDI: {moduleData.Name} " +
                      $"({moduleData.ModuleType})</color>");
            return true;
        }

        public bool TryDetachModule()
        {
            if (!IsOwner) return false;

            NetworkItem currentModule = _inventory.GetHelmetModule();
            if (currentModule == null)
            {
                Debug.Log("Çıkarılacak modül yok.");
                return false;
            }

            if (currentModule.Data is not HelmetModuleData moduleData) return false;

            bool addedToHandbar = _inventory.TryAddToHandbar(currentModule);
            if (!addedToHandbar)
            {
                Debug.Log("Handbar dolu, modül çıkarılamıyor.");
                return false;
            }

            _moduleActive = false;
            OnModuleStateChanged?.Invoke(moduleData.ModuleType, false);
            Debug.Log($"<color=cyan>KASK MODÜL ÇIKARILDI: {moduleData.Name}</color>");
            return true;
        }

        /// <summary>
        /// Modülü aç/kapat. PlayerInteraction tarafından toggle olarak çağrılır.
        /// </summary>
        public bool TryToggleModule()
        {
            if (!IsOwner) return false;

            NetworkItem module = _inventory.GetHelmetModule();
            if (module == null) return false;

            if (module.Data is not HelmetModuleData moduleData) return false;

            // Pil tamamen bittiyse açma
            if (module.Data.HasBattery && module.IsDepletedCompletely)
            {
                Debug.Log($"<color=red>{module.Data.Name} pili bitti, açılamıyor.</color>");
                return false;
            }

            _moduleActive = !_moduleActive;
            OnModuleStateChanged?.Invoke(moduleData.ModuleType, _moduleActive);

            Debug.Log($"<color=cyan>{moduleData.Name}: " +
                      $"{(_moduleActive ? "AÇIK" : "KAPALI")}</color>");
            return true;
        }

        public float GetModuleBatteryPercent()
        {
            NetworkItem module = _inventory.GetHelmetModule();
            if (module == null || !module.Data.HasBattery) return 1f;

            return module.MaxCharge > 0f
                ? module.CurrentCharge / module.MaxCharge
                : 0f;
        }

        public HelmetModuleType GetActiveModuleType()
        {
            NetworkItem module = _inventory.GetHelmetModule();
            if (module == null) return HelmetModuleType.Flashlight;

            return module.Data is HelmetModuleData data
                ? data.ModuleType
                : HelmetModuleType.Flashlight;
        }

        public bool IsModuleActive() => _moduleActive;

        public void OnHelmetRemoved()
        {
            NetworkItem module = _inventory.GetHelmetModule();
            if (module != null && module.Data is HelmetModuleData moduleData)
                OnModuleStateChanged?.Invoke(moduleData.ModuleType, false);

            _moduleActive = false;
            Debug.Log("<color=red>KASK ÇIKARILDI: HUD ve AR tarayıcı devre dışı.</color>");
        }
    }
}