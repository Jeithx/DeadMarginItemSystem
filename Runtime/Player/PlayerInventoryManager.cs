using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Logic;
using Items.Runtime.Data;
using Items.Runtime.Network;
using System.Collections.Generic;

namespace Items.Runtime.Player
{
    public class PlayerInventoryManager : NetworkBehaviour
    {
        [Header("Grid Config")]
        [SerializeField] private int _gridWidth = 6;
        [SerializeField] private int _gridHeight = 4;

        [Header("Hand Bones")]
        [SerializeField] private Transform _primaryHandBone;
        [SerializeField] private Transform _secondaryHandBone;

        [Header("Dependencies")]
        [SerializeField] private ConsumableSystem _consumableSystem;
        [SerializeField] private MineralInventory _mineralInventory;

        [Header("Database")]
        [SerializeField] private ItemDatabase _itemDatabase;

        // ── SLOT SABİTLERİ ────────────────────────────────────────────────────
        private const int BASE_BACKPACK_SLOTS = 0;
        private const int BACKPACK_WEIGHT_MULT_PERCENT = 90;
        private const float DEFIB_SLOT_COST = 2f;

        // ── SLOT REFERANSLARI ─────────────────────────────────────────────────
        private NetworkItem[] _handbarSlots = new NetworkItem[4];
        private int _activeHandbarIndex = 0;

        private NetworkItem _headSlot;
        private NetworkItem _backSlot;
        private NetworkItem _footSlot;
        private NetworkItem _backpackSlot;
        private NetworkItem _helmetModuleSlot;

        public InventoryContainer BackpackContainer { get; private set; }
        private int _currentBackpackSlots = BASE_BACKPACK_SLOTS;

        // ── PİL AKTİFLİK BAYRAKLARI ──────────────────────────────────────────
        // Hangi pilli eşyalar şu an aktif kullanımda?
        private bool _flashlightActive = false;
        private bool _defibActive = false;

        public void SetFlashlightActive(bool active) => _flashlightActive = active;
        public void SetDefibActive(bool active) => _defibActive = active;

        // ── AĞIRLIK ───────────────────────────────────────────────────────────
        public float TotalWeight => CalculateTotalWeight();

        // ── INIT ──────────────────────────────────────────────────────────────

        private void Awake()
        {
            BackpackContainer = new InventoryContainer(_gridWidth, _gridHeight);
        }

        // ── UPDATE: PİL DRAIN ─────────────────────────────────────────────────

        private void Update()
        {
            if (!IsOwner || !IsServer) return;
            TickBatteryDrain();
        }

        private void TickBatteryDrain()
        {
            float dt = Time.deltaTime;

            // Handbar'daki pilli eşyalar (Fener, Gelişmiş Fener vb.)
            foreach (NetworkItem item in _handbarSlots)
            {
                if (item == null || !item.Data.HasBattery) continue;
                if (!_flashlightActive) continue;

                item.ConsumeCharge(item.Data.BatteryDrainPerSecond * dt);
            }

            // Sırt slotu (Gelişmiş Defib)
            if (_backSlot != null &&
                _backSlot.Data.HasBattery &&
                _defibActive)
            {
                _backSlot.ConsumeCharge(_backSlot.Data.BatteryDrainPerSecond * dt);
            }

            // Kask modülü drain'i HelmetModuleManager yönetiyor, burada yapılmıyor
        }

        // ── PUBLIC API: ALMA ──────────────────────────────────────────────────

        public bool TryPickupItem(NetworkItem item)
        {
            if (!IsOwner) return false;

            if (item.Data.IsHeavyObject)
            {
                EquipHeavyItem(item);
                return true;
            }

            switch (item.Data.SlotType)
            {
                case ItemSlotType.Handbar: return TryAddToHandbar(item);
                case ItemSlotType.Backpack: return TryAddToBackpack(item);
                case ItemSlotType.Head: return TryEquipHead(item);
                case ItemSlotType.Back: return TryEquipBack(item);
                case ItemSlotType.Foot: return TryEquipFoot(item);
                default:
                    Debug.LogWarning($"{item.Data.Name} için slot tipi tanımsız.");
                    return false;
            }
        }

        // ── HANDBAR ───────────────────────────────────────────────────────────

        public bool TryAddToHandbar(NetworkItem item)
        {
            for (int i = 0; i < _handbarSlots.Length; i++)
            {
                if (_handbarSlots[i] == null)
                {
                    _handbarSlots[i] = item;
                    AttachToHand(item, _primaryHandBone);
                    Debug.Log($"<color=yellow>HANDBAR [{i}]: {item.Data.Name}</color>");
                    return true;
                }
            }
            Debug.Log("Handbar dolu.");
            return false;
        }

        public bool TryRemoveFromHandbar(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _handbarSlots.Length) return false;
            if (_handbarSlots[slotIndex] == null) return false;
            _handbarSlots[slotIndex] = null;
            return true;
        }

        public NetworkItem GetActiveHandbarItem()
        {
            return _handbarSlots[_activeHandbarIndex];
        }

        public void SetActiveHandbarIndex(int index)
        {
            if (index < 0 || index >= _handbarSlots.Length) return;
            _activeHandbarIndex = index;
        }

        // ── VÜCUT SLOTLARI ────────────────────────────────────────────────────

        public bool TryEquipHead(NetworkItem item)
        {
            if (_headSlot != null)
            {
                Debug.Log("Kafa slotu dolu, otomatik swap yapılmaz.");
                return false;
            }

            _helmetModuleSlot = null;
            _headSlot = item;
            Debug.Log($"<color=cyan>KAFA: {item.Data.Name} takıldı.</color>");
            return true;
        }

        public bool TryEquipHelmetModule(NetworkItem moduleItem)
        {
            if (_headSlot == null)
            {
                Debug.Log("Önce kask takılmalı.");
                return false;
            }

            if (_headSlot.Data is not HelmetData)
            {
                Debug.Log("Takılı başlık modül desteklemiyor.");
                return false;
            }

            if (_helmetModuleSlot != null)
            {
                Debug.Log("Kask modül slotu dolu. Önce mevcut modülü çıkar.");
                return false;
            }

            _helmetModuleSlot = moduleItem;
            Debug.Log($"<color=cyan>KASK MODÜL: {moduleItem.Data.Name} takıldı.</color>");
            return true;
        }

        public bool TryEquipBack(NetworkItem item)
        {
            if (_backSlot != null)
            {
                Debug.Log("Sırt slotu dolu, otomatik swap yapılmaz.");
                return false;
            }

            _backSlot = item;
            UpdateBackpackSlots();
            Debug.Log($"<color=cyan>SIRT: {item.Data.Name} takıldı.</color>");
            return true;
        }

        public bool TryEquipBackpack(NetworkItem item)
        {
            if (_backpackSlot != null)
            {
                Debug.Log("Çanta slotu dolu, otomatik swap yapılmaz.");
                return false;
            }

            if (_backSlot != null)
            {
                Debug.Log("Sırt slotu zaten dolu.");
                return false;
            }

            _backpackSlot = item;
            UpdateBackpackSlots();
            Debug.Log($"<color=cyan>ÇANTA: {item.Data.Name} takıldı, " +
                      $"+{_currentBackpackSlots} slot.</color>");
            return true;
        }

        public bool TryEquipFoot(NetworkItem item)
        {
            if (_footSlot != null)
            {
                Debug.Log("Ayak slotu dolu, otomatik swap yapılmaz.");
                return false;
            }

            _footSlot = item;
            Debug.Log($"<color=cyan>AYAK: {item.Data.Name} takıldı.</color>");
            return true;
        }

        // ── ÇANTA ─────────────────────────────────────────────────────────────

        public bool TryAddToBackpack(NetworkItem item)
        {
            if (_backpackSlot == null)
            {
                Debug.Log("Çanta yok, eşya çantaya eklenemiyor.");
                return false;
            }

            if (BackpackContainer.TryAddItem(item.Data, out InventorySlot slot))
            {
                Debug.Log($"ÇANTA: {item.Data.Name} → Grid {slot.GridPos}");
                RequestDespawnItemRpc(item.NetworkObjectId);
                return true;
            }

            Debug.Log("Çantada yer yok.");
            return false;
        }

        // ── KULLANMA ──────────────────────────────────────────────────────────

        public void UseActiveItem(Vector3 userPosition)
        {
            NetworkItem activeItem = GetActiveHandbarItem();
            if (activeItem == null) return;

            if (activeItem.Data.Category == ItemCategory.Consumable)
                _consumableSystem.UseConsumable(activeItem, userPosition);
        }

        // ── ÇANTA SLOT MATEMATİĞİ ────────────────────────────────────────────

        private void UpdateBackpackSlots()
        {
            int rawSlots = BASE_BACKPACK_SLOTS;

            if (_backpackSlot != null)
            {
                int tier = _backpackSlot.State.Value.UpgradeTier;
                rawSlots += tier == 0 ? 2 : 4;
            }

            if (_backSlot != null && _backSlot.Data.SlotType == ItemSlotType.Back)
                rawSlots -= (int)DEFIB_SLOT_COST;

            _currentBackpackSlots = Mathf.Max(0, rawSlots);
            BackpackContainer = new InventoryContainer(_gridWidth, _currentBackpackSlots);

            Debug.Log($"<color=white>ÇANTA SLOT: {_currentBackpackSlots} slot aktif.</color>");
        }

        // ── AĞIRLIK HESABI ────────────────────────────────────────────────────

        private float CalculateTotalWeight()
        {
            float bodyWeight = 0f;
            float handbarWeight = 0f;
            float backpackWeight = 0f;

            if (_headSlot != null) bodyWeight += _headSlot.Data.BaseWeight;
            if (_backSlot != null) bodyWeight += _backSlot.Data.BaseWeight;
            if (_footSlot != null) bodyWeight += _footSlot.Data.BaseWeight;
            if (_backpackSlot != null) bodyWeight += _backpackSlot.Data.BaseWeight;
            if (_helmetModuleSlot != null) bodyWeight += _helmetModuleSlot.Data.BaseWeight;

            foreach (NetworkItem item in _handbarSlots)
            {
                if (item != null)
                    handbarWeight += item.Data.BaseWeight;
            }

            if (_backpackSlot != null && BackpackContainer != null && _itemDatabase != null)
            {
                foreach (InventorySlot slot in BackpackContainer.Items)
                {
                    if (_itemDatabase.TryGet(slot.ItemID, out ItemData itemData))
                        backpackWeight += itemData.BaseWeight * slot.Quantity;
                }
            }

            return bodyWeight + handbarWeight +
                   (backpackWeight * (BACKPACK_WEIGHT_MULT_PERCENT / 100f));
        }

        // ── CO-OP TAŞIMA ──────────────────────────────────────────────────────

        private void EquipHeavyItem(NetworkItem item)
        {
            RequestGrabHeavyItemRpc(item.NetworkObjectId);
        }

        // ── RPCs ──────────────────────────────────────────────────────────────

        [Rpc(SendTo.Server)]
        private void RequestDespawnItemRpc(ulong networkObjectId)
        {
            if (NetworkManager.Singleton.SpawnManager.SpawnedObjects
                    .TryGetValue(networkObjectId, out NetworkObject netObj))
                netObj.Despawn();
        }

        [Rpc(SendTo.Server)]
        private void RequestGrabHeavyItemRpc(ulong networkObjectId)
        {
            if (NetworkManager.Singleton.SpawnManager.SpawnedObjects
                    .TryGetValue(networkObjectId, out NetworkObject netObj))
                netObj.TrySetParent(this.NetworkObject);
        }

        [Rpc(SendTo.Server)]
        private void RequestAttachToHandRpc(ulong itemId, ulong boneId)
        {
            if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects
                    .TryGetValue(itemId, out NetworkObject itemObj)) return;
            itemObj.TrySetParent(this.NetworkObject);
        }

        // ── GETTER'LAR ────────────────────────────────────────────────────────

        public NetworkItem GetHeadSlot() => _headSlot;
        public NetworkItem GetBackSlot() => _backSlot;
        public NetworkItem GetFootSlot() => _footSlot;
        public NetworkItem GetBackpackSlot() => _backpackSlot;
        public NetworkItem GetHelmetModule() => _helmetModuleSlot;
        public NetworkItem[] GetHandbarSlots() => _handbarSlots;
        public int GetCurrentBackpackSlots() => _currentBackpackSlots;

        // ── PRIVATE HELPERS ───────────────────────────────────────────────────

        private void AttachToHand(NetworkItem item, Transform handBone)
        {
            if (handBone == null) return;
            RequestAttachToHandRpc(item.NetworkObjectId, 0);
        }
    }
}