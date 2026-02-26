using System.ComponentModel;
using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewHelmet", menuName = "Items/Helmet Data")]
    public class HelmetData : ItemData
    {
        [Header("HUD Features")]
        public bool HasMinimap;
        public bool HasHealthIndicator;
        public bool HasScanSystem;      // Çevredeki nesne/düşman tarama

        [Header("Module Slot")]
        // Kasklarda yalnızca 1 modül yuvası vardır.
        // Bu alan editörde bilgi amaçlıdır; runtime'da PlayerInventoryManager yönetir.
        [SerializeField, ReadOnly] 
        private int _moduleSlotCount = 1;
        public int ModuleSlotCount => _moduleSlotCount;
    }

    // ── KASK MODÜL VERİSİ ────────────────────────────────────────────────────
    [CreateAssetMenu(fileName = "NewHelmetModule", menuName = "Items/Helmet Module Data")]
    public class HelmetModuleData : ItemData
    {
        [Header("Module Type")]
        public HelmetModuleType ModuleType;

        // Pil tüketen modüller için (Gece Görüş, Fener Modülü)
        // HasBattery = true ve MaxBattery değerini ItemData'dan kullan.
    }

    public enum HelmetModuleType
    {
        Radio,          // Telsiz modülü — mikrofon destekli iletişim
        Flashlight,     // Fener modülü — slot kaplamaz, eller serbest
        FaceProtection, // Korumalı kask — Facehugger saldırılarından korur
        NightVision     // Gece görüş gözlüğü — pil tüketir
    }
}