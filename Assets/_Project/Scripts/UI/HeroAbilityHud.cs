using Game.Core;
using Game.Economy;
using Game.Hero;
using Game.Levels;
using Game.Platform;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// What an ability button shows, shared by the quick bar and the hero panel so both read the same: its picture, its
    /// key, its label (name, cooldown or price) and whether it can be pressed now.
    /// </summary>
    public static class HeroAbilityHud
    {
        // The ability slots in order: the first is F or the left trigger, the second G or the right trigger, the third V or
        // a held X, the button that sends him to the next post.
        private static readonly GameAction[] SlotActions = { GameAction.HeroAbility1, GameAction.HeroAbility2, GameAction.HeroAbility3 };

        public static Sprite IconFor(HeroAbilityDefinition ability)
        {
            if (ability.Icon != null)
            {
                return ability.Icon;
            }

            switch (ability.Kind)
            {
                case HeroAbilityKind.GateRepair:
                case HeroAbilityKind.FieldRepair:
                    return IconFactory.Get(IconType.Repair);
                case HeroAbilityKind.Overclock:
                    return IconFactory.Get(IconType.Power);
                default:
                    return IconFactory.Get(IconType.Shockwave);
            }
        }

        /// <summary>The action of a slot's button, for its glyph.</summary>
        public static GameAction ActionOf(int slot) => SlotActions[slot];

        /// <summary>True when the slot's button on the device in use is held instead of pressed (it shares it with the next post).</summary>
        public static bool IsHeldButton(int slot, IInputProvider input) =>
            slot == HeroController.HeldPostSlot && input != null && input.ActiveDevice == InputDeviceKind.Gamepad;

        /// <summary>The key or pad button of a slot on the device in use ("F" or "LT"); empty without input or slot.</summary>
        public static string KeyFor(int slot, IInputProvider input)
        {
            return input != null && slot >= 0 && slot < SlotActions.Length ? input.PromptFor(SlotActions[slot]) : string.Empty;
        }

        /// <summary>The ability's name and key when ready, its cooldown while cooling, its price when it costs money.</summary>
        /// <param name="held">The button must be held: the label says so, or its glyph would read as the next post's.</param>
        public static string Label(HeroAbilityState state, string key, bool held = false)
        {
            HeroAbilityDefinition ability = state.Definition;
            if (!state.Ready)
            {
                return Loc.Format("hero.ability_cooldown", ability.DisplayName, state.SecondsLeft);
            }

            string name = ability.MoneyCost > 0 ? Loc.Format("hero.ability_price", ability.DisplayName, ability.MoneyCost) : ability.DisplayName;
            return UiKit.Keyed(key, held ? Loc.Format("hero.ability_hold", name) : name);
        }

        public static bool Affordable(HeroAbilityState state, Wallet wallet) => wallet.CanAfford(state.Definition.MoneyCost);

        /// <summary>
        /// C2-F5c: the words of the quick bar's order that sends the hero on, with his Dash on them when he has one: "Dash:
        /// Next post" while the next flight will be a dash, "Dash in 8s" while it cools down (the button still sends him, as
        /// an ordinary flight). The Dash has no button of its own, so the order that uses it shows it; the words stay as
        /// short as the ability labels above it, so they fit the bar at the readable size.
        /// </summary>
        public static string PostOrder(Commander hero, string order)
        {
            HeroAbilityState dash = hero.Dash;
            if (dash == null || hero.IsDown)
            {
                return order;
            }

            return dash.Ready ? Loc.Format("hero.dash_ready", order) : Loc.Format("hero.dash_cooldown", dash.SecondsLeft);
        }

        /// <summary>
        /// What a click on a slot's button does: asks for the ability. A slot that can charge (C2-F5b) is pressed and
        /// released by <see cref="HeroAbilityPress"/> instead, so the mouse can hold it; its click then does nothing.
        /// </summary>
        public static UnityAction ClickFor(Commander hero, int slot, LevelContext context)
        {
            if (hero.HeldAt(slot) != null)
            {
                return () => { };
            }

            return () => context.HeroAbilityRequested.Raise(slot);
        }

        /// <summary>Lets the mouse hold the button of a slot that can charge; other slots keep their click.</summary>
        public static void AddHold(Button button, Commander hero, int slot, LevelContext context)
        {
            if (hero.HeldAt(slot) != null)
            {
                button.gameObject.AddComponent<HeroAbilityPress>().Initialize(context, slot);
            }
        }
    }
}
