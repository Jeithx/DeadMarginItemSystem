using UnityEngine;
using Unity.Netcode;

namespace Items.Runtime.Logic
{
    /// <summary>
    /// Item kaynaklı stamina modifikatörlerini yönetir.
    /// Base karakter stamina sistemiyle doğrudan müdahale etmez;
    /// modifikatör değerlerini dışarıya expose eder, base sistem bunları okur.
    ///
    /// Marlboro Gold:
    ///   - Stamina tavanını geçici olarak 200'e çıkarır
    ///   - 5 sn boyunca tüketim çarpanını 0'a indirir (sıfır tüketim)
    ///   - Ağırlık cezasını yok sayar
    ///   - Süre bitince crash YOK
    ///   - Yenilenme kilidi: Stamina 100'ün ALTINA düşene kadar yenilenme başlamaz
    ///   - 100'ün altına düşünce tavan normale döner
    ///
    /// Painkiller:
    ///   - Tüketim çarpanını 0.25'e indirir (1/4 oranında azaltma)
    ///   - Stamina tavanını değiştirmez
    ///   - Art arda kullanımda süre toplamalı eklenir, çarpan katlanmaz
    /// </summary>
    public class StaminaSystem : NetworkBehaviour
    {
        // ── BASE SİSTEME KÖPRÜ ────────────────────────────────────────────────
        // Base karakter paketi bu property'leri okuyarak modifikatörleri uygular.

        /// <summary>
        /// Anlık stamina tavan override'ı.
        /// 0 ise base sistem kendi tavanını kullanır.
        /// Marlboro Gold aktifken 200 döner.
        /// </summary>
        public float StaminaCapOverride { get; private set; } = 0f;

        /// <summary>
        /// Stamina tüketim çarpanı. Base sistem bunu tüketim hesabında çarpar.
        /// Normal: 1.0 | Painkiller: 0.25 | Marlboro aktif 5sn: 0.0
        /// </summary>
        public float ConsumptionMultiplier { get; private set; } = 1f;

        /// <summary>
        /// True iken base sistem ağırlık cezasını tüketim hesabına katmaz.
        /// Marlboro Gold aktif 5sn boyunca true olur.
        /// </summary>
        public bool IgnoreWeightPenalty { get; private set; } = false;

        /// <summary>
        /// True iken base sistem stamina yenilemesini durdurur.
        /// Marlboro Gold stamina 100'ün altına düşene kadar true kalır.
        /// </summary>
        public bool RegenLocked { get; private set; } = false;

        /// <summary>
        /// Marlboro Gold yenilenme kilidi için eşik.
        /// Base sistem stamina bu değerin altına düştüğünde kilidi kaldırmak için
        /// NotifyStaminaDroppedBelowThreshold() çağırır.
        /// </summary>
        public float RegenUnlockThreshold { get; private set; } = 100f;

        // ── RUNTIME STATE ─────────────────────────────────────────────────────
        private float _marlboroTimer;
        private bool _marlboroPhaseActive;   // 5sn sıfır tüketim fazı
        private bool _marlboroRegenLocked;   // Stamina 100 altına düşme bekleniyor

        private float _painkillerTimer;
        private bool _painkillerActive;

        // ── EVENTLER ─────────────────────────────────────────────────────────
        // Base sistem veya UI bunlara abone olur
        public event System.Action<float> OnCapOverrideChanged;       // Yeni tavan değeri
        public event System.Action<float> OnConsumptionMultiplierChanged;
        public event System.Action<bool> OnIgnoreWeightChanged;
        public event System.Action<bool> OnRegenLockChanged;

        // ── UPDATE ────────────────────────────────────────────────────────────
        private void Update()
        {
            if (!IsOwner) return;
            TickMarlboro();
            TickPainkiller();
        }

        // ── PUBLIC API ────────────────────────────────────────────────────────

        /// <summary>
        /// Marlboro Gold kullanıldığında ConsumableSystem tarafından çağrılır.
        /// </summary>
        public void ActivateMarlboro(float duration, float capOverride)
        {
            if (!IsOwner) return;

            // Tavan override
            StaminaCapOverride = capOverride;
            OnCapOverrideChanged?.Invoke(StaminaCapOverride);

            // 5sn sıfır tüketim fazı
            _marlboroTimer = duration;
            _marlboroPhaseActive = true;
            SetConsumptionMultiplier(0f);

            // Ağırlık cezası kaldır
            IgnoreWeightPenalty = true;
            OnIgnoreWeightChanged?.Invoke(true);

            // Yenilenme kilidi
            _marlboroRegenLocked = true;
            RegenLocked = true;
            OnRegenLockChanged?.Invoke(true);

            Debug.Log("<color=magenta>MARLBORO GOLD aktif!</color>");
        }

        /// <summary>
        /// Painkiller kullanıldığında ConsumableSystem tarafından çağrılır.
        /// Art arda kullanımda süre toplamalı eklenir.
        /// </summary>
        public void ActivatePainkiller(float duration)
        {
            if (!IsOwner) return;

            // Süre toplamalı eklenir, çarpan katlanmaz
            _painkillerTimer += duration;
            _painkillerActive = true;
            SetConsumptionMultiplier(0.25f);

            Debug.Log($"<color=cyan>PAİNKİLLER aktif! Süre: {_painkillerTimer:F1}sn</color>");
        }

        /// <summary>
        /// Base karakter sistemi, stamina RegenUnlockThreshold'un altına düştüğünde
        /// bu metodu çağırır. Marlboro Gold yenilenme kilidini kaldırır.
        /// </summary>
        public void NotifyStaminaDroppedBelowThreshold()
        {
            if (!IsOwner || !_marlboroRegenLocked) return;

            // Tavan normale döner
            StaminaCapOverride = 0f;
            OnCapOverrideChanged?.Invoke(0f);

            // Kilit kalkar
            _marlboroRegenLocked = false;
            RegenLocked = false;
            OnRegenLockChanged?.Invoke(false);

            Debug.Log("<color=magenta>MARLBORO kilit kalktı, stamina yenileniyor.</color>");
        }

        // ── PRIVATE ───────────────────────────────────────────────────────────

        private void TickMarlboro()
        {
            if (!_marlboroPhaseActive) return;

            _marlboroTimer -= Time.deltaTime;

            if (_marlboroTimer <= 0f)
            {
                // 5sn bitti — crash yok, sadece tüketim ve ağırlık cezası normale döner
                _marlboroPhaseActive = false;
                _marlboroTimer = 0f;

                IgnoreWeightPenalty = false;
                OnIgnoreWeightChanged?.Invoke(false);

                // Painkiller hâlâ aktifse onun çarpanına dön, yoksa normale
                SetConsumptionMultiplier(_painkillerActive ? 0.25f : 1f);

                // Not: RegenLocked hâlâ true kalır, base sistem
                // NotifyStaminaDroppedBelowThreshold() çağırana kadar devam eder.
                Debug.Log("<color=magenta>MARLBORO 5sn fazı bitti.</color>");
            }
        }

        private void TickPainkiller()
        {
            if (!_painkillerActive) return;

            _painkillerTimer -= Time.deltaTime;

            if (_painkillerTimer <= 0f)
            {
                _painkillerActive = false;
                _painkillerTimer = 0f;

                // Marlboro hâlâ aktifse ona bırak, yoksa normale dön
                SetConsumptionMultiplier(_marlboroPhaseActive ? 0f : 1f);

                Debug.Log("<color=cyan>PAİNKİLLER süresi bitti.</color>");
            }
        }

        private void SetConsumptionMultiplier(float value)
        {
            // Birden fazla etki aynı anda aktifse en düşük çarpanı uygula
            float newValue = value;

            if (_marlboroPhaseActive) newValue = Mathf.Min(newValue, 0f);
            if (_painkillerActive)    newValue = Mathf.Min(newValue, 0.25f);

            ConsumptionMultiplier = newValue;
            OnConsumptionMultiplierChanged?.Invoke(ConsumptionMultiplier);
        }
    }
}