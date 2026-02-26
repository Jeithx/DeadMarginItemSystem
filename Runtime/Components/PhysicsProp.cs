using UnityEngine;
using Items.Runtime.Network;
using Items.Runtime.Data;

namespace Items.Runtime.Components
{
    /// <summary>
    /// Yere atılan fizik tabanlı objelere takılır.
    /// Taşınırken fizik kapanır, bırakılınca tekrar açılır.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PhysicsProp : NetworkItem
    {
        private Rigidbody _rb;
        private Collider  _col;

        private void Awake()
        {
            _rb  = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();
        }

        protected override void OnStateChanged(ItemRuntimeState oldState, ItemRuntimeState newState)
        {
            base.OnStateChanged(oldState, newState);

            bool isCarried = newState.IsBeingCarried;

            _rb.isKinematic = isCarried;
            _rb.useGravity  = !isCarried;

            // İki elli taşımada ikinci oyuncu da tutmuşsa log
            if (newState.PrimaryCarrierID != 0 && newState.SecondaryCarrierID != 0)
            {
                Debug.Log($"<color=green>CO-OP CARRY: {_staticData.Name} — " +
                          $"P:{newState.PrimaryCarrierID} S:{newState.SecondaryCarrierID}</color>");
            }

            // Pil tamamen bittiyse görsel uyarı (opsiyonel — UI sistemi bunu event ile alır)
            if (_staticData.HasBattery && newState.CurrentBattery <= 0f)
            {
                Debug.Log($"<color=red>PİL BITTI: {_staticData.Name}</color>");
            }
        }
    }
}