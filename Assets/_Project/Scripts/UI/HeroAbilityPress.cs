using Game.Levels;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.UI
{
    /// <summary>
    /// C2-F5b: the mouse on the button of an ability slot that can charge (Charged Slash). The left button going down
    /// presses the slot, as the key or the trigger does, and the button stays held in the level context until it comes
    /// up again (or the button goes away), so a held click charges the blade and letting go swings it.
    /// </summary>
    public sealed class HeroAbilityPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private const int NotHeld = -1;

        private LevelContext _context;
        private int _slot;

        public void Initialize(LevelContext context, int slot)
        {
            _context = context;
            _slot = slot;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_context == null || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            _context.HeroAbilityPointerHeld = _slot;
            _context.HeroAbilityRequested.Raise(_slot);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                Release();
            }
        }

        private void OnDisable() => Release();

        private void Release()
        {
            if (_context != null && _context.HeroAbilityPointerHeld == _slot)
            {
                _context.HeroAbilityPointerHeld = NotHeld;
            }
        }
    }
}
