using Unity.Netcode;
using Unity.Collections;

namespace Items.Runtime.Data
{
    public struct ItemRuntimeState : INetworkSerializable, System.IEquatable<ItemRuntimeState>
    {
        public FixedString32Bytes ItemID;

        // ── SCRAP ────────────────────────────────────────────────────────────
        public int ScrapValue;

        // ── PİL / ŞARJ ───────────────────────────────────────────────────────
        // Tüm pil tabanlı eşyalar için tek alan.
        // HasBattery = false olan eşyalarda bu alan yok sayılır.
        public float CurrentBattery;

        // ── SİLAH ────────────────────────────────────────────────────────────
        public int CurrentAmmo;         // Şarj tabanlı silahlar için (Taser, Ray-Gun)

        // ── UPGRADE SEVİYESİ ─────────────────────────────────────────────────
        // 0 = Baz form, 1 = Ara form, 2 = Final form
        public int UpgradeTier;

        // ── TÜKETİLEBİLİR KULLANIM HAKKI ─────────────────────────────────────
        // Consumable'lar için (Spray 2, Painkiller 3 vb.)
        // Silahlardan semantik olarak ayrı tutuldu.
        public int RemainingUses;

        // ── MİNERAL GRAM ─────────────────────────────────────────────────────
        // Sadece Mineral kategorisindeki itemlerde geçerli.
        public float MineralGrams;

        // ── BOT BİRLEŞTİRME ──────────────────────────────────────────────────
        // Birleşik botun içerdiği iki tip.
        // Birleşmemişse her ikisi de BotType.None olur.
        public BotType CombinedBotTypeA;
        public BotType CombinedBotTypeB;

        // ── CO-OP TAŞIMA ─────────────────────────────────────────────────────
        public bool IsBeingCarried;
        public ulong PrimaryCarrierID;
        public ulong SecondaryCarrierID;

        // ── NETWORK SERİALİZASYON ────────────────────────────────────────────
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ItemID);
            serializer.SerializeValue(ref ScrapValue);
            serializer.SerializeValue(ref CurrentBattery);
            serializer.SerializeValue(ref CurrentAmmo);
            serializer.SerializeValue(ref UpgradeTier);
            serializer.SerializeValue(ref RemainingUses);
            serializer.SerializeValue(ref MineralGrams);
            serializer.SerializeValue(ref CombinedBotTypeA);
            serializer.SerializeValue(ref CombinedBotTypeB);
            serializer.SerializeValue(ref IsBeingCarried);
            serializer.SerializeValue(ref PrimaryCarrierID);
            serializer.SerializeValue(ref SecondaryCarrierID);
        }

        public bool Equals(ItemRuntimeState other)
        {
            return ItemID == other.ItemID &&
                   ScrapValue == other.ScrapValue &&
                   CurrentBattery == other.CurrentBattery &&
                   CurrentAmmo == other.CurrentAmmo &&
                   UpgradeTier == other.UpgradeTier &&
                   RemainingUses == other.RemainingUses &&
                   MineralGrams == other.MineralGrams &&
                   CombinedBotTypeA == other.CombinedBotTypeA &&
                   CombinedBotTypeB == other.CombinedBotTypeB &&
                   IsBeingCarried == other.IsBeingCarried &&
                   PrimaryCarrierID == other.PrimaryCarrierID &&
                   SecondaryCarrierID == other.SecondaryCarrierID;
        }
    }
}