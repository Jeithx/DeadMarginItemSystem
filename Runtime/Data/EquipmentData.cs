using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewEquipment", menuName = "Items/Equipment Data")]
    public class EquipmentData : ItemData
    {
        [Header("Equipment Type")]
        public EquipmentType EquipmentType;

        [Header("Slot Capacity")]
        // Çanta sistemi için — kaç slot saðlar
        // Düz Çanta: 2, Geliþmiþ Çanta: 4, Exoskeleton: 4
        public int SlotCapacity;

        [Header("Exoskeleton")]
        // True ise aðýrlýk azaltma bonusu var (Exoskeleton)
        public bool HasWeightReduction;
        public float WeightReductionMultiplier = 1f; // 0.8 = %20 azaltma

        [Header("Lock / Trap")]
        // Maymuncuk ve Trap Disarm için
        public bool CanPickLocks;
        public bool CanDisarmTraps;

        [Header("Defib")]
        // Baz Defib: el tipi, tek kullaným
        // Geliþmiþ Defib: sýrt tipi, þarj edilebilir
        public bool IsBackMounted;   // True ise sýrt slotuna takýlýr
        public bool IsRechargeable;  // True ise þarj istasyonunda þarj edilir
    }

    public enum EquipmentType
    {
        Bag,        // Çanta, Geliþmiþ Çanta, Exoskeleton
        Flashlight, // Fener, Geliþmiþ Fener
        Lockpick,   // Maymuncuk, Trap Disarm
        Defib,      // Baz Defib, Geliþmiþ Defib
        Telsiz,      // Telsiz
    }
}