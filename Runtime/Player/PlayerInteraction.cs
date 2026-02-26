using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using Items.Runtime.Network;
using Items.Runtime.Input;
using Items.Runtime.Logic;

namespace Items.Runtime.Player
{
    /// <summary>
    /// Oyuncu etkileşim sistemi.
    /// Raycast ile çevreyi tarar, input eventlerine abone olur
    /// ve ilgili sisteme yönlendirir.
    ///
    /// Yönlendirme tablosu:
    ///   Silah            → WeaponSystem
    ///   Consumable       → ConsumableSystem (PlayerInventoryManager üzerinden)
    ///   Kask Modülü      → HelmetModuleManager
    ///   Crafting Tezgahı → CraftingBench
    ///   Yerden Alma      → PlayerInventoryManager
    ///   Bırakma          → NetworkItem.RequestDropRpc
    /// </summary>
    public class PlayerInteraction : NetworkBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float _interactionDistance = 3.0f;
        [SerializeField] private LayerMask _interactionLayer;
        [SerializeField] private Transform _cameraRoot;

        [Header("Dependencies")]
        [SerializeField] private InputReader            _inputReader;
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private WeaponSystem           _weaponSystem;
        [SerializeField] private ConsumableSystem       _consumableSystem;
        [SerializeField] private HelmetModuleManager    _helmetModuleManager;
        [SerializeField] private CraftingBench          _craftingBench;
        [SerializeField] private MineralInventory       _mineralInventory;

        // ── RUNTIME STATE ─────────────────────────────────────────────────────
        private IInteractable _currentInteractable;
        private CraftingBench _focusedBench;   // Bakılan tezgah referansı

        // ── NETWORK SPAWN ─────────────────────────────────────────────────────

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;

            _inputReader.OnInteractEvent       += HandleInteract;
            _inputReader.OnDropEvent           += HandleDrop;
            _inputReader.OnFireEvent           += HandlePrimaryFire;
            _inputReader.OnSecondaryFireEvent  += HandleSecondaryFire;
            _inputReader.OnUseItemEvent        += HandleUseItem;
            _inputReader.OnHandbarSelectEvent  += HandleHandbarSelect;
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner) return;

            _inputReader.OnInteractEvent       -= HandleInteract;
            _inputReader.OnDropEvent           -= HandleDrop;
            _inputReader.OnFireEvent           -= HandlePrimaryFire;
            _inputReader.OnSecondaryFireEvent  -= HandleSecondaryFire;
            _inputReader.OnUseItemEvent        -= HandleUseItem;
            _inputReader.OnHandbarSelectEvent  -= HandleHandbarSelect;
        }

        // ── UPDATE ────────────────────────────────────────────────────────────

        private void Update()
        {
            if (!IsOwner) return;
            CheckForInteractables();
        }

        // ── RAYCAST ───────────────────────────────────────────────────────────

        private void CheckForInteractables()
        {
            Ray ray = new Ray(_cameraRoot.position, _cameraRoot.forward);

            if (Physics.Raycast(ray, out RaycastHit hit,
                    _interactionDistance, _interactionLayer))
            {
                // Crafting tezgahı kontrolü
                if (hit.collider.TryGetComponent(out CraftingBench bench))
                {
                    _focusedBench        = bench;
                    _currentInteractable = null;
                    return;
                }

                _focusedBench = null;

                // IInteractable kontrolü
                if (hit.collider.TryGetComponent(out IInteractable interactable))
                {
                    if (_currentInteractable != interactable)
                    {
                        _currentInteractable = interactable;
                        Debug.Log($"Bakılıyor: {_currentInteractable.InteractionPrompt}");
                    }
                    return;
                }
            }

            _currentInteractable = null;
            _focusedBench        = null;
        }

        // ── INPUT HANDLERS ────────────────────────────────────────────────────

        /// <summary>
        /// E tuşu — yerden al, kapı aç, tezgahla etkileşim vb.
        /// </summary>
        private void HandleInteract()
        {
            // Crafting tezgahına bakıyorsa UI'ı aç
            // (UI sistemi OnCraftingBenchFocused event'ine abone olur)
            if (_focusedBench != null)
            {
                Debug.Log("Crafting tezgahı açılıyor.");
                return;
            }

            if (_currentInteractable == null) return;
            if (!_currentInteractable.CanInteract(OwnerClientId)) return;

            // Kask modülü mü?
            if (_currentInteractable is NetworkItem item)
            {
                if (item.Data.Category == ItemCategory.Helmet &&
                    item.Data is HelmetModuleData)
                {
                    _helmetModuleManager.TryAttachModule(item);
                    return;
                }

                // Normal eşya alma
                _inventory.TryPickupItem(item);
            }

            _currentInteractable.Interact(OwnerClientId);
        }

        /// <summary>
        /// G tuşu — eldeki eşyayı bırak.
        /// </summary>
        private void HandleDrop()
        {
            NetworkItem activeItem = _inventory.GetActiveHandbarItem();
            if (activeItem == null) return;

            activeItem.RequestDropRpc(OwnerClientId);

            // Handbar slotunu temizle
            int activeIndex = GetActiveHandbarIndex();
            _inventory.TryRemoveFromHandbar(activeIndex);

            Debug.Log($"BIRAKTI: {activeItem.Data.Name}");
        }

        /// <summary>
        /// Sol tık — primary fire veya yakın dövüş.
        /// </summary>
        private void HandlePrimaryFire()
        {
            NetworkItem activeItem = _inventory.GetActiveHandbarItem();
            if (activeItem == null) return;

            if (activeItem.Data.Category != ItemCategory.Weapon) return;

            WeaponData weaponData = activeItem.Data as WeaponData;
            if (weaponData == null) return;

            // Yakın dövüş mü?
            if (weaponData.Range <= 0f)
            {
                // Levye kapı kırma
                if (weaponData.CanForceOpenDoors && _currentInteractable != null)
                {
                    if (_currentInteractable is NetworkItem targetItem)
                    {
                        _weaponSystem.ForceInteract(targetItem.NetworkObjectId);
                        return;
                    }
                }

                // Normal yakın dövüş
                RaycastToTarget(out ulong targetId, out Vector3 hitPos);
                _weaponSystem.MeleeAttack(targetId, hitPos);
                return;
            }

            // Menzilli silah
            RaycastToTarget(out ulong rangedTargetId, out Vector3 rangedHitPos);
            _weaponSystem.PrimaryFire(rangedTargetId, rangedHitPos);
        }

        /// <summary>
        /// Sağ tık — secondary fire (Alan Taser gibi).
        /// </summary>
        private void HandleSecondaryFire()
        {
            NetworkItem activeItem = _inventory.GetActiveHandbarItem();
            if (activeItem == null) return;
            if (activeItem.Data.Category != ItemCategory.Weapon) return;

            RaycastToTarget(out _, out Vector3 hitPos);
            _weaponSystem.SecondaryFire(hitPos);
        }

        /// <summary>
        /// F tuşu — aktif consumable kullan.
        /// </summary>
        private void HandleUseItem()
        {
            NetworkItem activeItem = _inventory.GetActiveHandbarItem();
            if (activeItem == null) return;

            if (activeItem.Data.Category == ItemCategory.Consumable)
            {
                _inventory.UseActiveItem(transform.position);
                return;
            }

            // Fener, telsiz gibi toggle'lanabilir ekipmanlar
            if (activeItem.Data.Category == ItemCategory.Equipment)
            {
                HandleEquipmentToggle(activeItem);
            }
        }

        /// <summary>
        /// 1-4 tuşları — handbar slot seçimi.
        /// </summary>
        private void HandleHandbarSelect(int index)
        {
            _inventory.SetActiveHandbarIndex(index);
            Debug.Log($"Handbar slot seçildi: {index}");
        }

        // ── PRIVATE HELPERS ───────────────────────────────────────────────────

        /// <summary>
        /// Kamera yönünde raycast atar, hedef NetworkObject varsa ID'sini döner.
        /// </summary>
        private void RaycastToTarget(out ulong targetId, out Vector3 hitPosition)
        {
            targetId    = 0;
            hitPosition = _cameraRoot.position + _cameraRoot.forward * _interactionDistance;

            Ray ray = new Ray(_cameraRoot.position, _cameraRoot.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, _interactionDistance))
            {
                hitPosition = hit.point;

                if (hit.collider.TryGetComponent(out NetworkObject netObj))
                    targetId = netObj.NetworkObjectId;
            }
        }

        private void HandleEquipmentToggle(NetworkItem item)
        {
            if (item.Data is HelmetModuleData)
            {
                _helmetModuleManager.TryToggleModule();
            }
            else if (item.Data.HasBattery)
            {
                // Fener gibi handbar'daki pilli eşyalar
                bool isFlashlight = item.Data.Category == ItemCategory.Equipment;
                _inventory.SetFlashlightActive(isFlashlight
                    ? !_inventory.GetHandbarSlots()[GetActiveHandbarIndex()].Data.HasBattery
                    : false);
            }
        }

        private int GetActiveHandbarIndex()
        {
            NetworkItem[] slots = _inventory.GetHandbarSlots();
            NetworkItem   active = _inventory.GetActiveHandbarItem();

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == active) return i;
            }
            return 0;
        }
    }
}