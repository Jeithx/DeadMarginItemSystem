using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using Items.Runtime.Network;

namespace Items.Runtime.Logic
{
    /// <summary>
    /// Tüm consumable eşyaların efektlerini tetikler.
    /// StaminaSystem, BleedingSystem ve base health sistemini köprüler.
    ///
    /// Desteklenen eşyalar:
    ///   - First Aid Spray  : Kanama varsa durdur / yoksa +15 HP
    ///   - Painkiller       : HP yenileme + stamina tüketim azaltma
    ///   - Marlboro Gold    : Stamina tavan boost + ağırlık cezası kaldır
    ///   - Ses Bombası      : Belirtilen pozisyonda ses üretir
    ///   - Pembe Sıvı       : Asansör önüne ışınla
    /// </summary>
    public class ConsumableSystem : NetworkBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private StaminaSystem _staminaSystem;
        [SerializeField] private BleedingSystem _bleedingSystem;

        // Base health sistemi dışarıdan inject edilir
        // Interface üzerinden bağlanır, doğrudan referans tutmuyoruz
        public event System.Action<float> OnHealRequested;       // Base health sistemi abone olur
        public event System.Action<float> OnHealOverTimeRequested; // HP/sn, süre ayrıca verilir
        public event System.Action<Vector3> OnTeleportRequested; // Pembe Sıvı
        public event System.Action<Vector3, float, float> OnNoiseRequested; // pos, radius, duration

        // ── PUBLIC API ────────────────────────────────────────────────────────

        /// <summary>
        /// Oyuncu bir consumable kullandığında PlayerInventoryManager tarafından çağrılır.
        /// </summary>
        public bool UseConsumable(NetworkItem item, Vector3 userPosition)
        {
            if (!IsOwner) return false;

            if (item.Data is not ConsumableData consumableData)
            {
                Debug.LogWarning($"{item.Data.Name} bir Consumable değil.");
                return false;
            }

            if (!item.State.Value.IsBeingCarried) return false;

            // Kullanım hakkı kontrolü
            if (consumableData.HasLimitedUses && item.State.Value.RemainingUses <= 0)
            {
                Debug.Log($"{consumableData.Name} kullanım hakkı bitti.");
                return false;
            }

            // Tüm efektleri uygula
            bool anyEffectApplied = false;
            foreach (ConsumableEffect effect in consumableData.Effects)
            {
                bool applied = ApplyEffect(effect, userPosition);
                if (applied) anyEffectApplied = true;
            }

            if (!anyEffectApplied) return false;

            // Kullanım hakkını düş, sunucuya bildir
            ConsumeUseRpc(item.NetworkObjectId);
            return true;
        }

        // ── PRIVATE: EFEKT UYGULAYICILAR ─────────────────────────────────────

        private bool ApplyEffect(ConsumableEffect effect, Vector3 userPosition)
        {
            switch (effect.EffectType)
            {
                case ConsumableEffectType.HealFlat:
                    return ApplyHealFlat(effect);

                case ConsumableEffectType.StopBleeding:
                    return ApplyStopBleeding(effect);

                case ConsumableEffectType.HealOverTime:
                    return ApplyHealOverTime(effect);

                case ConsumableEffectType.StaminaReduction:
                    return ApplyPainkillerStamina(effect);

                case ConsumableEffectType.StaminaBoost:
                    return ApplyMarlboro(effect);

                case ConsumableEffectType.Teleport:
                    return ApplyTeleport();

                case ConsumableEffectType.Noise:
                    return ApplyNoise(effect, userPosition);

                default:
                    Debug.LogWarning($"Tanımsız efekt tipi: {effect.EffectType}");
                    return false;
            }
        }

        // First Aid Spray — kanama varsa durdur, yoksa HP ver
        // BleedingSystem hangi efektin uygulanacağına karar verir
        private bool ApplyHealFlat(ConsumableEffect effect)
        {
            if (_bleedingSystem == null)
            {
                OnHealRequested?.Invoke(effect.FlatAmount);
                return true;
            }

            FirstAidResult result = _bleedingSystem.ApplyFirstAid(effect.FlatAmount);

            if (!result.Success) return false;

            if (result.HealApplied > 0f)
                OnHealRequested?.Invoke(result.HealApplied);

            Debug.Log(result.StoppedBleed
                ? $"<color=green>First Aid: Kanama durduruldu.</color>"
                : $"<color=green>First Aid: +{result.HealApplied} HP</color>");

            return true;
        }

        // First Aid Spray'in StopBleeding efekti — doğrudan kanama durdur
        private bool ApplyStopBleeding(ConsumableEffect effect)
        {
            if (_bleedingSystem == null) return false;
            if (!_bleedingSystem.IsBleeding) return false;

            _bleedingSystem.StopBleeding();
            return true;
        }

        // Painkiller — HP yenileme (HealOverTime)
        private bool ApplyHealOverTime(ConsumableEffect effect)
        {
            if (effect.Duration <= 0f || effect.AmountPerSecond <= 0f)
            {
                Debug.LogWarning("HealOverTime: Geçersiz değerler.");
                return false;
            }

            // Base health sistemi bu event'e abone olup kendi coroutine'ini başlatır
            OnHealOverTimeRequested?.Invoke(effect.AmountPerSecond);

            Debug.Log($"<color=green>PAİNKİLLER HP: {effect.AmountPerSecond}/sn x {effect.Duration}sn</color>");
            return true;
        }

        // Painkiller — Stamina tüketim azaltma
        private bool ApplyPainkillerStamina(ConsumableEffect effect)
        {
            if (_staminaSystem == null) return false;

            _staminaSystem.ActivatePainkiller(effect.Duration);
            return true;
        }

        // Marlboro Gold — Stamina tavan boost + ağırlık cezası kaldır
        private bool ApplyMarlboro(ConsumableEffect effect)
        {
            if (_staminaSystem == null) return false;

            _staminaSystem.ActivateMarlboro(effect.Duration, effect.StaminaCapOverride);

            Debug.Log($"<color=magenta>MARLBORO: {effect.Duration}sn, " +
                      $"tavan {effect.StaminaCapOverride}</color>");
            return true;
        }

        // Pembe Sıvı — Asansör önüne ışınla
        private bool ApplyTeleport()
        {
            // Asansör pozisyonu sabit bir referans noktası,
            // dışarıdan LevelManager veya benzeri bir sistem inject eder
            OnTeleportRequested?.Invoke(Vector3.zero); // Pozisyon dışarıdan doldurulur
            Debug.Log("<color=cyan>PEMBE SIVI: Işınlanma tetiklendi.</color>");
            return true;
        }

        // Ses Bombası — Belirtilen alanda ses üretir, düşmanları çeker
        private bool ApplyNoise(ConsumableEffect effect, Vector3 throwPosition)
        {
            OnNoiseRequested?.Invoke(throwPosition, effect.EffectRadius, effect.Duration);
            Debug.Log($"<color=yellow>SES BOMBASI: {effect.Duration}sn, " +
                      $"yarıçap {effect.EffectRadius}m</color>");
            return true;
        }

        // ── SERVER RPC ────────────────────────────────────────────────────────

        [Rpc(SendTo.Server)]
        private void ConsumeUseRpc(ulong networkObjectId)
        {
            if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects
                    .TryGetValue(networkObjectId, out NetworkObject netObj)) return;

            if (!netObj.TryGetComponent(out NetworkItem item)) return;

            var state = item.State.Value;

            if (item.Data.HasLimitedUses)
            {
                state.RemainingUses--;

                // Kullanım hakkı bittiyse ve tek kullanımlıksa despawn et
                if (state.RemainingUses <= 0 && item.Data.MaxUses == 1)
                {
                    item.NetworkObject.Despawn();
                    return;
                }
            }

            item.State.Value = state;
        }
    }
}