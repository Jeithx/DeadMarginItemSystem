using UnityEngine;
using Unity.Netcode;

namespace Items.Runtime.Logic
{
    /// <summary>
    /// Kanama durumunu yönetir. Player Health sistemiyle köprü kurar.
    /// First Aid Spray kullanım davranışını belirler:
    ///   - Kanama varsa → Kanamayı durdurur, HP vermez
    ///   - Kanama yoksa → +15 HP verir, kanama durumu yok sayılır
    /// </summary>
    public class BleedingSystem : NetworkBehaviour
    {
        // ── STATE ─────────────────────────────────────────────────────────────
        private bool _isBleeding;

        public bool IsBleeding => _isBleeding;

        // Base health sistemi bu evente abone olarak kanama hasarını uygular
        public event System.Action<bool> OnBleedingStateChanged;

        /// <summary>
        /// Hasar sistemi tarafından çağrılır. Kanama başlatır.
        /// </summary>
        public void StartBleeding()
        {
            if (!IsOwner || _isBleeding) return;

            _isBleeding = true;
            OnBleedingStateChanged?.Invoke(true);
            SyncBleedingRpc(true);

            Debug.Log("<color=red>KANAMA başladı!</color>");
        }

        /// <summary>
        /// First Aid Spray tarafından çağrılır. Kanamayı durdurur.
        /// </summary>
        public void StopBleeding()
        {
            if (!IsOwner || !_isBleeding) return;

            _isBleeding = false;
            OnBleedingStateChanged?.Invoke(false);
            SyncBleedingRpc(false);

            Debug.Log("<color=green>KANAMA durdu.</color>");
        }

        /// <summary>
        /// First Aid Spray bu metodu çağırır.
        /// Kanama durumuna göre doğru etkiyi döner.
        /// </summary>
        public FirstAidResult ApplyFirstAid(float healAmount)
        {
            if (!IsOwner)
                return new FirstAidResult { Success = false };

            if (_isBleeding)
            {
                StopBleeding();
                return new FirstAidResult
                {
                    Success       = true,
                    StoppedBleed  = true,
                    HealApplied   = 0f  // Kanama varsa HP yok
                };
            }
            else
            {
                return new FirstAidResult
                {
                    Success      = true,
                    StoppedBleed = false,
                    HealApplied  = healAmount  // Kanama yoksa HP ver
                };
            }
        }

        // ── NETWORK SYNC ──────────────────────────────────────────────────────
        // Diğer oyuncular kanama animasyonu/efekti için state'i bilmeli

        [Rpc(SendTo.Everyone)]
        private void SyncBleedingRpc(bool isBleeding)
        {
            if (IsOwner) return; // Owner zaten güncelledi

            _isBleeding = isBleeding;
            OnBleedingStateChanged?.Invoke(isBleeding);
        }
    }

    // ── SONUÇ YAPISI ──────────────────────────────────────────────────────────
    public struct FirstAidResult
    {
        public bool Success;
        public bool StoppedBleed;
        public float HealApplied;
    }
}