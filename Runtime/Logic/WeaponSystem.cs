using UnityEngine;
using Unity.Netcode;
using Items.Runtime.Data;
using Items.Runtime.Network;
using Items.Runtime.Player;

namespace Items.Runtime.Logic
{
    public class WeaponSystem : NetworkBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerInventoryManager _inventory;

        public event System.Action<ulong, int, Vector3> OnDamageDealt;
        public event System.Action<ulong, float> OnStunApplied;
        public event System.Action<Vector3, float, int, float> OnAreaEffectTriggered;
        public event System.Action<ulong> OnForceInteractTriggered;
        public event System.Action<int> OnFireModeChanged;
        public event System.Action<int, int> OnAmmoChanged;

        private int _currentFireMode = 0;

        // ── PUBLIC API ────────────────────────────────────────────────────────

        public void PrimaryFire(ulong targetId, Vector3 hitPosition)
        {
            if (!IsOwner) return;

            NetworkItem weapon = _inventory.GetActiveHandbarItem();
            if (!ValidateWeapon(weapon, out WeaponData weaponData)) return;

            if (!HasEnoughAmmo(weapon, weaponData.PrimaryChargeCost))
            {
                Debug.Log($"{weaponData.Name} şarjı yetersiz.");
                return;
            }

            ApplyPrimaryEffect(weapon, weaponData, targetId, hitPosition, transform.position);
            ConsumeAmmoRpc(weapon.NetworkObjectId, weaponData.PrimaryChargeCost);
        }

        public void SecondaryFire(Vector3 hitCenter)
        {
            if (!IsOwner) return;

            NetworkItem weapon = _inventory.GetActiveHandbarItem();
            if (!ValidateWeapon(weapon, out WeaponData weaponData)) return;

            if (weaponData.FireModeCount < 2)
            {
                Debug.Log($"{weaponData.Name} secondary fire desteklemiyor.");
                return;
            }

            if (!HasEnoughAmmo(weapon, weaponData.SecondaryChargeCost))
            {
                Debug.Log($"{weaponData.Name} şarjı yetersiz.");
                return;
            }

            ApplySecondaryEffect(weapon, weaponData, hitCenter);
            ConsumeAmmoRpc(weapon.NetworkObjectId, weaponData.SecondaryChargeCost);
        }

        public void MeleeAttack(ulong targetId, Vector3 hitPosition)
        {
            if (!IsOwner) return;

            NetworkItem weapon = _inventory.GetActiveHandbarItem();
            if (!ValidateWeapon(weapon, out WeaponData weaponData)) return;

            if (weaponData.Range > 0f)
            {
                Debug.Log($"{weaponData.Name} yakın dövüş silahı değil.");
                return;
            }

            int damage = weaponData.PrimaryDamage > 0
                ? weaponData.PrimaryDamage
                : weaponData.BaseDamage;

            RequestDamageRpc(targetId, damage, hitPosition);
            OnDamageDealt?.Invoke(targetId, damage, hitPosition);

            Debug.Log($"<color=red>YAKINDÖVÜŞ: {weaponData.Name} → " +
                      $"{damage} HP @ {targetId}</color>");
        }

        public void ForceInteract(ulong targetObjectId)
        {
            if (!IsOwner) return;

            NetworkItem weapon = _inventory.GetActiveHandbarItem();
            if (!ValidateWeapon(weapon, out WeaponData weaponData)) return;

            if (!weaponData.CanForceOpenDoors)
            {
                Debug.Log($"{weaponData.Name} kapı/sandık kıramaz.");
                return;
            }

            OnForceInteractTriggered?.Invoke(targetObjectId);
            Debug.Log("<color=yellow>LEVYE: Kapı/sandık zorlandı.</color>");
        }

        public void ContinuousFire(ulong targetId, Vector3 hitPosition)
        {
            if (!IsOwner) return;

            NetworkItem weapon = _inventory.GetActiveHandbarItem();
            if (!ValidateWeapon(weapon, out WeaponData weaponData)) return;

            if (!weaponData.DealsDamageOverTime) return;

            float tickDamage = weaponData.BaseDamage * weaponData.DamageTickRate * Time.deltaTime;
            int damage = Mathf.RoundToInt(tickDamage);

            if (damage <= 0) return;

            RequestDamageRpc(targetId, damage, hitPosition);
            OnDamageDealt?.Invoke(targetId, damage, hitPosition);
        }

        // ── PRIVATE: ATEŞLEME EFEKTLERİ ──────────────────────────────────────

        private void ApplyPrimaryEffect(
            NetworkItem weapon,
            WeaponData weaponData,
            ulong targetId,
            Vector3 hitPosition,
            Vector3 userPosition)
        {
            int damage = weaponData.PrimaryDamage > 0
                ? weaponData.PrimaryDamage
                : weaponData.BaseDamage;

            // Mesafeye göre hasar düşürme
            if (weaponData.HasDamageFalloff)
            {
                float distance = Vector3.Distance(userPosition, hitPosition);
                float t = Mathf.InverseLerp(
                    weaponData.FullDamageRange,
                    weaponData.MaxEffectiveRange,
                    distance
                );
                float multiplier = Mathf.Lerp(1f, weaponData.MinDamageMultiplier, t);
                damage = Mathf.RoundToInt(damage * multiplier);
            }

            if (damage > 0)
            {
                RequestDamageRpc(targetId, damage, hitPosition);
                OnDamageDealt?.Invoke(targetId, damage, hitPosition);
            }

            if (weaponData.PrimaryStunDuration > 0f)
            {
                RequestStunRpc(targetId, weaponData.PrimaryStunDuration);
                OnStunApplied?.Invoke(targetId, weaponData.PrimaryStunDuration);
            }

            Debug.Log($"<color=red>PRIMARY FIRE: {weaponData.Name} → " +
                      $"{damage} HP, {weaponData.PrimaryStunDuration}sn stun " +
                      $"@ {targetId}</color>");
        }

        private void ApplySecondaryEffect(
            NetworkItem weapon,
            WeaponData weaponData,
            Vector3 hitCenter)
        {
            int damage = weaponData.SecondaryDamage > 0
                ? weaponData.SecondaryDamage
                : weaponData.BaseDamage;

            OnAreaEffectTriggered?.Invoke(
                hitCenter,
                weaponData.SecondaryRadius,
                damage,
                weaponData.SecondaryStunDuration
            );

            RequestAreaEffectRpc(
                hitCenter,
                weaponData.SecondaryRadius,
                damage,
                weaponData.SecondaryStunDuration
            );

            Debug.Log($"<color=red>SECONDARY FIRE: {weaponData.Name} → " +
                      $"{damage} HP, {weaponData.SecondaryRadius}m alan, " +
                      $"{weaponData.SecondaryStunDuration}sn stun</color>");
        }

        // ── HELPERS ───────────────────────────────────────────────────────────

        private bool ValidateWeapon(NetworkItem item, out WeaponData weaponData)
        {
            weaponData = null;

            if (item == null)
            {
                Debug.Log("Elde silah yok.");
                return false;
            }

            if (item.Data is not WeaponData data)
            {
                Debug.Log($"{item.Data.Name} bir silah değil.");
                return false;
            }

            weaponData = data;
            return true;
        }

        private bool HasEnoughAmmo(NetworkItem weapon, int cost)
        {
            return weapon.State.Value.CurrentAmmo >= cost;
        }

        // ── SERVER RPCs ───────────────────────────────────────────────────────

        [Rpc(SendTo.Server)]
        private void ConsumeAmmoRpc(ulong weaponNetId, int amount)
        {
            if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects
                    .TryGetValue(weaponNetId, out NetworkObject netObj)) return;

            if (!netObj.TryGetComponent(out NetworkItem item)) return;

            var state = item.State.Value;
            state.CurrentAmmo = Mathf.Max(0, state.CurrentAmmo - amount);
            item.State.Value = state;

            NotifyAmmoChangedRpc(
                state.CurrentAmmo,
                item.Data is WeaponData wd ? wd.MaxCharges : 0
            );
        }

        [Rpc(SendTo.Server)]
        private void RequestDamageRpc(ulong targetId, int damage, Vector3 hitPosition)
        {
            Debug.Log($"[SERVER] HASAR: {damage} HP → {targetId} @ {hitPosition}");
        }

        [Rpc(SendTo.Server)]
        private void RequestStunRpc(ulong targetId, float duration)
        {
            Debug.Log($"[SERVER] STUN: {duration}sn → {targetId}");
        }

        [Rpc(SendTo.Server)]
        private void RequestAreaEffectRpc(
            Vector3 center,
            float radius,
            int damage,
            float stunDuration)
        {
            Collider[] hits = Physics.OverlapSphere(center, radius);
            foreach (Collider hit in hits)
            {
                if (hit.TryGetComponent(out NetworkObject target))
                {
                    Debug.Log($"[SERVER] ALAN HASAR: {damage} HP, " +
                              $"{stunDuration}sn stun → {target.NetworkObjectId}");
                }
            }
        }

        [Rpc(SendTo.Everyone)]
        private void NotifyAmmoChangedRpc(int current, int max)
        {
            OnAmmoChanged?.Invoke(current, max);
        }
    }
}