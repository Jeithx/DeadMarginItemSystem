using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Items.Runtime.Input
{
    [CreateAssetMenu(fileName = "InputReader", menuName = "Items/Input Reader")]
    public class InputReader : ScriptableObject, PlayerInputActions.IPlayerActions
    {
        private PlayerInputActions _inputActions;

        // ── MEVCUT EVENTLER ───────────────────────────────────────────────────
        public event UnityAction OnInteractEvent     = delegate { };
        public event UnityAction OnDropEvent         = delegate { };
        public event UnityAction OnFireEvent         = delegate { };

        // ── YENİ EVENTLER ─────────────────────────────────────────────────────
        public event UnityAction OnSecondaryFireEvent = delegate { };  // Sağ tık
        public event UnityAction OnReloadEvent        = delegate { };  // Silah yeniden şarj
        public event UnityAction OnUseItemEvent       = delegate { };  // Consumable kullan
        public event UnityAction OnInventoryEvent     = delegate { };  // TAB — envanter aç/kapat

        // Handbar slot seçimi (1-4)
        public event UnityAction<int> OnHandbarSelectEvent = delegate { };

        private void OnEnable()
        {
            if (_inputActions == null)
            {
                _inputActions = new PlayerInputActions();
                _inputActions.Player.SetCallbacks(this);
            }
            _inputActions.Enable();
        }

        private void OnDisable()
        {
            _inputActions.Disable();
        }

        // ── MEVCUT CALLBACKS ──────────────────────────────────────────────────

        public void OnInteract(InputAction.CallbackContext context)
        {
            if (context.phase == InputActionPhase.Performed)
                OnInteractEvent.Invoke();
        }

        public void OnDrop(InputAction.CallbackContext context)
        {
            if (context.phase == InputActionPhase.Performed)
                OnDropEvent.Invoke();
        }

        public void OnFire(InputAction.CallbackContext context)
        {
            if (context.phase == InputActionPhase.Performed)
                OnFireEvent.Invoke();
        }

        // ── YENİ CALLBACKS ────────────────────────────────────────────────────
        // Not: Bu metodlar PlayerInputActions'a yeni action'lar eklendikten sonra
        // interface üzerinden otomatik bağlanacak. Şimdilik manuel çağrım için
        // public wrapper olarak bırakıyoruz.

        public void TriggerSecondaryFire()  => OnSecondaryFireEvent.Invoke();
        public void TriggerReload()         => OnReloadEvent.Invoke();
        public void TriggerUseItem()        => OnUseItemEvent.Invoke();
        public void TriggerInventory()      => OnInventoryEvent.Invoke();
        public void TriggerHandbarSelect(int index) => OnHandbarSelectEvent.Invoke(index);
    }
}