using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using Items.Runtime.Network;
using Items.Runtime.Player;

namespace Items.Runtime.Logic
{
    /// <summary>
    /// Bot sistemi yöneticisi.
    /// Kurallar (GDD):
    ///   - Tek bir ayak slotu var
    ///   - 3 tip bot: SoundReducer, Jump, Sprint
    ///   - İki farklı bot tezgahta birleştirilebilir
    ///   - Birleşmiş bot tekrar birleştirilemez
    ///   - Her botun baz ve gelişmiş formu var
    ///
    /// Bot efektleri base karakter paketine modifikatör olarak iletilir.
    /// Bu sınıf sadece efekt değerlerini expose eder.
    /// </summary>
    public class BotManager : NetworkBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private CraftingBench _craftingBench;
        [SerializeField] private MineralInventory _mineralInventory;

        // ── BASE SİSTEME KÖPRÜ ────────────────────────────────────────────────
        // Base karakter paketi bu property'leri okur

        /// <summary>
        /// Ses azaltma miktarı (dB). 0 = efekt yok.
        /// Base hareket sistemi bu değeri ayak sesine uygular.
        /// </summary>
        public float SoundReductionDB { get; private set; } = 0f;

        /// <summary>
        /// Zıplama yükseklik çarpanı. 1.0 = normal.
        /// Base zıplama sistemi bunu yükseklik hesabında çarpar.
        /// </summary>
        public float JumpHeightMultiplier { get; private set; } = 1f;

        /// <summary>
        /// True ise çift zıplama aktif.
        /// </summary>
        public bool HasDoubleJump { get; private set; } = false;

        /// <summary>
        /// True ise dash aktif.
        /// </summary>
        public bool HasDash { get; private set; } = false;

        /// <summary>
        /// True ise diagonal boost (Zıpla + Dash) aktif.
        /// </summary>
        public bool HasDiagonalBoost { get; private set; } = false;

        /// <summary>
        /// Sprint hız çarpanı. 1.0 = normal.
        /// Base hareket sistemi bunu sprint hızına çarpar.
        /// </summary>
        public float SprintSpeedMultiplier { get; private set; } = 1f;

        /// <summary>
        /// Sprint stamina tüketim çarpanı. 1.0 = normal, 0.5 = yarı tüketim.
        /// </summary>
        public float SprintStaminaMultiplier { get; private set; } = 1f;

        // Efekt değişince base sistem güncellenir
        public event System.Action OnBotEffectsChanged;

        // ── PUBLIC API ────────────────────────────────────────────────────────

        /// <summary>
        /// Bot takıldığında veya çıkarıldığında efektleri yeniden hesaplar.
        /// PlayerInventoryManager'dan çağrılır.
        /// </summary>
        public void RefreshBotEffects()
        {
            // Efektleri sıfırla
            SoundReductionDB        = 0f;
            JumpHeightMultiplier    = 1f;
            HasDoubleJump           = false;
            HasDash                 = false;
            HasDiagonalBoost        = false;
            SprintSpeedMultiplier   = 1f;
            SprintStaminaMultiplier = 1f;

            NetworkItem footItem = _inventory.GetFootSlot();
            if (footItem == null)
            {
                OnBotEffectsChanged?.Invoke();
                return;
            }

            if (footItem.Data is not BotData botData)
            {
                OnBotEffectsChanged?.Invoke();
                return;
            }

            // Birleşik bot ise her iki tipin efektini de uygula
            if (botData.IsCombined)
            {
                ApplyBotTypeEffect(botData.CombinedTypeA, botData, footItem.State.Value.UpgradeTier);
                ApplyBotTypeEffect(botData.CombinedTypeB, botData, footItem.State.Value.UpgradeTier);
            }
            else
            {
                ApplyBotTypeEffect(botData.PrimaryBotType, botData, footItem.State.Value.UpgradeTier);
            }

            OnBotEffectsChanged?.Invoke();

            Debug.Log($"<color=cyan>BOT EFEKTLERİ GÜNCELLENDİ: " +
                      $"Ses:{SoundReductionDB}dB | " +
                      $"Zıplama:{JumpHeightMultiplier}x | " +
                      $"Sprint:{SprintSpeedMultiplier}x</color>");
        }

        /// <summary>
        /// Tezgahta bot upgrade işlemi.
        /// CraftingBench üzerinden değil, doğrudan bot upgrade mantığını yönetir.
        /// </summary>
        public bool TryUpgradeBot(NetworkItem botItem)
        {
            if (!IsOwner) return false;

            if (botItem.Data is not BotData botData)
            {
                Debug.Log($"{botItem.Data.Name} bir bot değil.");
                return false;
            }

            if (botItem.State.Value.UpgradeTier >= 1)
            {
                Debug.Log($"{botData.Name} zaten gelişmiş formda.");
                return false;
            }

            // Upgrade maliyeti playtestlerle netleşecek
            // Şimdilik recipe sistemine devrediyoruz
            bool success = _craftingBench.TryUpgrade(
                botItem,
                _mineralInventory,
                out string resultID
            );

            if (success)
            {
                Debug.Log($"<color=green>BOT UPGRADE: {botData.Name} → {resultID}</color>");
                RefreshBotEffects();
            }

            return success;
        }

        // ── PRIVATE ───────────────────────────────────────────────────────────

        private void ApplyBotTypeEffect(BotType type, BotData data, int tier)
        {
            // Tier 0 = baz değer, Tier 1 = gelişmiş değer
            bool isUpgraded = tier >= 1;

            switch (type)
            {
                case BotType.SoundReducer:
                    // Baz: ses azalır | Gelişmiş: daha fazla ses azalması
                    SoundReductionDB += isUpgraded
                        ? data.UpgradedStatValue
                        : data.BaseStatValue;
                    break;

                case BotType.Jump:
                    // Baz: zıplama yüksekliği artar
                    // Gelişmiş: çift zıplama + dash açılır
                    JumpHeightMultiplier *= isUpgraded
                        ? data.UpgradedStatValue
                        : data.BaseStatValue;

                    if (isUpgraded)
                    {
                        HasDoubleJump    = data.HasDoubleJump;
                        HasDash          = data.HasDash;
                        HasDiagonalBoost = data.HasDiagonalBoost;
                    }
                    break;

                case BotType.Sprint:
                    // Baz: koşma hızı artar, ses desibeli artmaz (sessiz sprint)
                    // Gelişmiş: stamina tüketimi azalır
                    SprintSpeedMultiplier *= isUpgraded
                        ? data.UpgradedStatValue
                        : data.BaseStatValue;

                    if (isUpgraded)
                        SprintStaminaMultiplier *= 0.75f; // Gelişmiş: %25 stamina tasarrufu

                    break;

                case BotType.None:
                    break;
            }
        }
    }
}