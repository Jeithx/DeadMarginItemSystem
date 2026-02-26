using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;

namespace Items.Runtime.Network
{
    [RequireComponent(typeof(NetworkObject))]
    public abstract class NetworkItem : NetworkBehaviour, IInteractable, IChargeable
    {
        [Header("Static Data")]
        [SerializeField] protected ItemData _staticData;

        // State: Sunucu yazar, herkes okur
        public NetworkVariable<ItemRuntimeState> State = new NetworkVariable<ItemRuntimeState>(
            new ItemRuntimeState(),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public ItemData Data => _staticData;

        // ── IChargeable ───────────────────────────────────────────────────────
        // Pil sistemi olmayan eşyalarda bu değerler 0 döner, işlem yapılmaz.
        public float CurrentCharge => State.Value.CurrentBattery;
        public float MaxCharge => _staticData.HasBattery ? _staticData.MaxBattery : 0f;
        public bool IsFullyCharged => _staticData.HasBattery && 
                                      State.Value.CurrentBattery >= _staticData.MaxBattery;
        public bool IsDepletedCompletely => _staticData.HasBattery && 
                                            State.Value.CurrentBattery <= 0f;

        public void Charge(float amount)
        {
            if (!IsServer || !_staticData.HasBattery) return;

            var newState = State.Value;
            newState.CurrentBattery = Mathf.Clamp(
                newState.CurrentBattery + amount,
                0f,
                _staticData.MaxBattery
            );
            State.Value = newState;
        }

        public bool ConsumeCharge(float amount)
        {
            if (!IsServer || !_staticData.HasBattery) return false;
            if (State.Value.CurrentBattery < amount) return false;

            var newState = State.Value;
            newState.CurrentBattery -= amount;
            State.Value = newState;
            return true;
        }

        // ── NETWORK ───────────────────────────────────────────────────────────
        public override void OnNetworkSpawn()
        {
            if (IsServer) InitializeState();
            State.OnValueChanged += OnStateChanged;
        }

        public override void OnNetworkDespawn()
        {
            State.OnValueChanged -= OnStateChanged;
        }

        protected virtual void InitializeState()
        {
            var newState = new ItemRuntimeState
            {
                ItemID             = _staticData.ID,
                UpgradeTier        = 0,
                CurrentAmmo        = 0,
                RemainingUses      = _staticData.HasLimitedUses ? _staticData.MaxUses : 0,
                MineralGrams       = 0f,
                CombinedBotTypeA   = BotType.None,
                CombinedBotTypeB   = BotType.None,
                IsBeingCarried     = false,
                PrimaryCarrierID   = 0,
                SecondaryCarrierID = 0,
                CurrentBattery     = _staticData.HasBattery ? _staticData.MaxBattery : 0f,
            };

            if (_staticData is ScrapData scrapData)
            {
                float raw        = Random.Range(scrapData.MinRawPrice, scrapData.MaxRawPrice);
                float multiplier = GetRarityMultiplier(scrapData.Rarity);
                newState.ScrapValue = Mathf.RoundToInt(raw * multiplier);
            }

            State.Value = newState;
        }

        private float GetRarityMultiplier(RarityTier tier)
        {
            switch (tier)
            {
                case RarityTier.Common:    return 1.0f;
                case RarityTier.Rare:      return 1.5f;
                case RarityTier.Legendary: return 2.5f;
                case RarityTier.Mythic:    return 4.0f;
                default:                   return 1.0f;
            }
        }

        protected virtual void OnStateChanged(ItemRuntimeState oldState, ItemRuntimeState newState)
        {
            bool isCarried = newState.IsBeingCarried;
            if (TryGetComponent(out Rigidbody rb))
            {
                rb.isKinematic = isCarried;
                rb.useGravity  = !isCarried;
            }

            if (newState.PrimaryCarrierID != 0 && newState.SecondaryCarrierID != 0)
            {
                Debug.Log($"<color=green>CO-OP: {_staticData.Name} taşınıyor!</color>");
            }
        }

        // ── INTERACTION ───────────────────────────────────────────────────────
        public string InteractionPrompt
        {
            get
            {
                if (State.Value.IsBeingCarried)
                {
                    if (_staticData.IsHeavyObject && State.Value.SecondaryCarrierID == 0)
                        return "Grab Back Handle (Co-op)";
                    return "";
                }
                return $"Pick up {_staticData.Name}";
            }
        }

        public bool CanInteract(ulong interactorId)
        {
            if (State.Value.PrimaryCarrierID == interactorId ||
                State.Value.SecondaryCarrierID == interactorId)
                return false;

            if (_staticData.IsHeavyObject &&
                State.Value.PrimaryCarrierID != 0 &&
                State.Value.SecondaryCarrierID == 0)
                return true;

            return !State.Value.IsBeingCarried;
        }

        public void Interact(ulong interactorId)
        {
            RequestGrabRpc(interactorId);
        }

        [Rpc(SendTo.Server)]
        private void RequestGrabRpc(ulong interactorId)
        {
            ItemRuntimeState currentState = State.Value;

            if (!currentState.IsBeingCarried)
            {
                currentState.IsBeingCarried  = true;
                currentState.PrimaryCarrierID = interactorId;
            }
            else if (_staticData.IsHeavyObject && currentState.SecondaryCarrierID == 0)
            {
                currentState.SecondaryCarrierID = interactorId;
            }
            else return;

            State.Value = currentState;
        }

        [Rpc(SendTo.Server)]
        public void RequestDropRpc(ulong interactorId)
        {
            ItemRuntimeState currentState = State.Value;

            if (currentState.PrimaryCarrierID == interactorId)
            {
                currentState.PrimaryCarrierID   = 0;
                currentState.SecondaryCarrierID = 0;
                currentState.IsBeingCarried     = false;
            }
            else if (currentState.SecondaryCarrierID == interactorId)
            {
                currentState.SecondaryCarrierID = 0;
            }

            State.Value = currentState;
        }
    }
}