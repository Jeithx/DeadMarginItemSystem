using UnityEngine;

namespace Items.Runtime.Data
{
    // ── SLOT TİPLERİ ──────────────────────────────────────────────────────────
    public enum ItemSlotType
    {
        None,
        Handbar,      // Elle tutulan eşyalar (1-4 arası slot, Fener, Silah, Spray vb.)
        TwoHanded,    // İki el gerektiren ağır eşyalar (Motor, Büyük Hurda) — Co-op
        Backpack,     // Çantaya giren eşyalar
        Back,         // Sırt slotu — Gelişmiş Defib
        Head,         // Kask slotu
        Foot          // Bot (ayak) slotu
    }

    // ── EŞyA KATEGORİLERİ ────────────────────────────────────────────────────
    public enum ItemCategory
    {
        Weapon,       // Silahlar (Levye, Taser, Pompalı, Flamethrower, Ray-Gun)
        Equipment,    // Aktif ekipmanlar (Fener, Maymuncuk, Çanta, Defib, Telsiz)
        Consumable,   // Tüketilebilirler (Spray, Painkiller, Ses Bombası, Pembe Sıvı, Marlboro)
        Mineral,      // Madenler (Demir, Bakır, Altın, İplik)
        Scrap,        // Hurda eşyalar
        Helmet,       // Kask ve kask modülleri
        Bot           // Ayak botları
    }

    // ── NADİRLİK SEVİYELERİ ──────────────────────────────────────────────────
    public enum RarityTier
    {
        Common,
        Uncommon,
        Rare,
        Legendary,
        Mythic
    }

    // ── MADEN TÜRLERİ ────────────────────────────────────────────────────────
    public enum MineralType
    {
        Iron,         // Demir — fiziksel & mekanik geliştirmeler
        Copper,       // Bakır — elektronik & enerji geliştirmeler
        Gold,         // Altın — nadir & yüksek güçlü dönüşümler
        Plastik,      // Plastik — genel amaçlı dönüşümler, özellikle iplik için
        Thread        // İplik — plastikten dönüştürülür, dokuma & hafif ekipmanlar
    }

    // ── BOT TİPLERİ ───────────────────────────────────────────────────────────
    public enum BotType
    {
        None,
        SoundReducer, // Ses azaltan bot
        SoundReducerboosted, // Gelişmiş ses azaltan bot
        Jump,         // Zıplama botu
        Jumpboosted,  // gelişmiş zıplama botu   
        Sprint,       // Sprint botu
        Sprintboosted // gelişmiş  Sprint botu

    }

    // ── CRAFTING OPERASYON TİPLERİ ───────────────────────────────────────────
    public enum CraftingOperationType
    {
        Upgrade,              // Baz eşyayı bir üst forma dönüştürme
        Combine,              // İki ayrı eşyayı birleştirme (Bot kombine vb.)
        MaterialConversion    // Ham madde dönüştürme (Plastik → İplik)
    }

    // ── CONSUMABLE ETKİ TİPLERİ ──────────────────────────────────────────────
    public enum ConsumableEffectType
    {
        HealFlat,         // Anlık sabit HP (First Aid Spray — kanama yoksa)
        HealOverTime,     // Zamanla HP (Painkiller)
        StopBleeding,     // Kanamayı durdur, HP yok (First Aid Spray — kanama varsa)
        StaminaBoost,     // Stamina tavan ve tüketim etkisi (Marlboro Gold)
        StaminaReduction, // Stamina tüketimini azalt (Painkiller yan etkisi)
        Teleport,         // Anlık ışınlanma (Pembe Sıvı)
        Noise             // Ses bombası — düşmanları çeker
    }

    // ── INTERFACE: ETKİLEŞİM ─────────────────────────────────────────────────
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        bool CanInteract(ulong interactorId);
        void Interact(ulong interactorId);
    }

    // ── INTERFACE: PİL / ŞARJ SİSTEMİ ───────────────────────────────────────
    // Pil tüketebilen her eşya bu interface'i implemente eder.
    // Garajdaki şarj istasyonu bu interface üzerinden tüm eşyaları şarj eder.
    public interface IChargeable
    {
        float CurrentCharge { get; }   // Anlık şarj (0 - MaxCharge)
        float MaxCharge { get; }       // Maksimum şarj kapasitesi
        bool IsFullyCharged { get; }   // Dolu mu?
        bool IsDepletedCompletely { get; } // Tamamen bitti mi?

        /// <summary>
        /// Şarj istasyonu tarafından çağrılır. amount kadar şarj ekler.
        /// </summary>
        void Charge(float amount);

        /// <summary>
        /// Kullanım sırasında çağrılır. amount kadar şarj tüketir.
        /// Yeterli şarj yoksa false döner.
        /// </summary>
        bool ConsumeCharge(float amount);
    }

    // ── INTERFACE: KULLANILABILIR (CONSUMABLE) ────────────────────────────────
    // Tüketilebilir her eşya bu interface'i implemente eder.
    public interface IUsable
    {
        int RemainingUses { get; }   // Kalan kullanım hakkı
        bool HasUsesLeft { get; }    // Kullanım hakkı var mı?

        /// <summary>
        /// Eşyayı kullan. Başarılıysa true döner, kullanım hakkı azalır.
        /// Kullanım hakkı bittiyse eşya yok edilmeli.
        /// </summary>
        bool Use(ulong userId);
    }
}