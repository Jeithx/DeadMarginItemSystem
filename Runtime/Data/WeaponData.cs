using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewWeapon", menuName = "Items/Weapon Data")]
    public class WeaponData : ItemData
    {
        [Header("Base Combat")]
        public int BaseDamage;
        public float Range;             // Metre cinsinden. 0 = yakın dövüş

        [Header("Distance Falloff")]
        public bool HasDamageFalloff;
        public float FullDamageRange = 5f;
        public float MaxEffectiveRange = 20f;
        public float MinDamageMultiplier = 0.1f;

        [Header("Charge / Ammo")]
        public int MaxCharges;          // Taser: 3, Ray-Gun: 3, Levye: 0
        // Şarj tabanlı silahlar için pil değil MaxCharges kullanılır.
        // HasBattery = false olarak bırak bu eşyalarda.

        [Header("Fire Modes")]
        // Kaç ateş modu var? (1 = sadece sol tık, 2 = sol+sağ tık)
        public int FireModeCount = 1;

        [Header("Primary Fire (Sol Tık)")]
        public int PrimaryChargeCost  = 1;    // Kaç şarj tüketir
        public float PrimaryStunDuration;     // Stun süresi (Taser için)
        public int PrimaryDamage;             // 0 ise BaseDamage kullanılır

        [Header("Secondary Fire (Sağ Tık)")]
        public int SecondaryChargeCost = 2;
        public float SecondaryStunDuration;
        public int SecondaryDamage;
        public float SecondaryRadius;         // Alan hasarı yarıçapı (Alan Taser için)

        [Header("Special Flags")]
        // Levye gibi çevre etkileşimi olan silahlar için
        public bool CanForceOpenDoors;
        // Flamethrower gibi süreli hasar verenler için
        public bool DealsDamageOverTime;
        public float DamageTickRate;          // Saniyede kaç kez hasar verir
    }
}