using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewBot", menuName = "Items/Bot Data")]
    public class BotData : ItemData
    {
        [Header("Bot Type")]
        public BotType PrimaryBotType;

        [Header("Upgrade Stats")]
        // Baz form değerleri
        public float BaseStatValue;
        [Tooltip("Ses azaltan bot için dB azalma, sprint bot için hız çarpanı vb.")]
        public string StatDescription;

        // Gelişmiş form değerleri
        public float UpgradedStatValue;
        public string UpgradedStatDescription;

        [Header("Combine Rules")]
        // Bu bot zaten birleştirilmiş mi?
        // True ise başka bir botla tekrar birleştirilemez.
        public bool IsCombined;

        // Birleşikse hangi iki tip?
        public BotType CombinedTypeA;
        public BotType CombinedTypeB;

        [Header("Jump Bot Special")]
        // Sadece Jump Bot için geçerli hareket kombinasyonları
        public bool HasDoubleJump;
        public bool HasDash;
        public bool HasDiagonalBoost;  // Zıpla + Dash kombinasyonu
    }
}