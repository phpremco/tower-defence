using System.Collections.Generic;
using Game.Core;
using Game.Hero;
using Game.Levels;
using Game.Platform;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Opens when the player clicks a spot where the hero can stand. If the hero is there, the panel is its card:
    /// name, where it is and its health bar, with a button for the next post and his abilities (the repair
    /// shows what it costs and is disabled when the player cannot pay). If the hero is elsewhere, the panel is the
    /// post's name over a single "move here" icon. Keys and gamepad buttons are shortcuts for the same actions.
    /// </summary>
    public sealed class HeroPanelView : MonoBehaviour
    {
        // Room for the post and two abilities; a third one makes the panel a column wider.
        private const float MinFullWidth = 600f;
        private const float FullHeight = 250f;
        private const float PromptWidth = 340f;
        private const float PromptHeight = 180f;
        private const float IconSize = 84f;
        private const float ColumnWidth = 190f;
        private const float Padding = 16f;
        private const float HeaderHeight = 36f;
        private const float StateHeight = 32f;
        private const float LabelHeight = 36f;
        private const float BarHeight = 10f;
        private const float BarGap = 6f;
        private const float ButtonBottom = 46f;
        private const float LabelBottom = 10f;
        private const float AboveHero = 70f;
        private const float BelowHero = 40f;
        private const float TopReserve = 90f;
        private const float BottomReserve = 165f;
        private const float LowHealthFraction = 0.35f;
        private const float MidHealthFraction = 0.65f;
        // The panel also follows what raises no event of its own, such as the guarded gate's health for the repair.
        private const float RefreshSeconds = 0.1f;
        private static readonly Color TextColor = new Color(0.9f, 0.95f, 1f);
        private static readonly Color DimColor = new Color(0.55f, 0.6f, 0.7f);
        private static readonly Color HeaderColor = new Color(0.7f, 0.8f, 0.95f);
        private static readonly Color DownColor = new Color(1f, 0.5f, 0.45f);
        private static readonly Color Unaffordable = new Color(1f, 0.55f, 0.5f);
        private static readonly Color Backdrop = new Color(0.05f, 0.09f, 0.18f, 0.9f);
        private static readonly Color PostTint = new Color(0.5f, 0.6f, 1f);
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        private LevelContext _context;
        private Commander _hero;
        private RectTransform _root;
        private Camera _camera;
        private RectTransform _panel;

        /// <summary>The open hero menu, for the HUD keep-out.</summary>
        public RectTransform Panel => _panel;
        private float _fullWidth = MinFullWidth;
        private Text _header;
        private Text _state;
        private RectTransform _healthBar;
        private Image _healthFill;
        private Button _postButton;
        private Text _postLabel;
        private readonly List<HeroAbilityButton> _abilities = new List<HeroAbilityButton>();
        private IInputProvider _input;
        private Font _font;
        private float _nextRefresh;
        private bool _tending;
        private int _openedFrame;
        private GameObject _lastButton;
        private Selectable[] _row;

        public void Initialize(LevelContext context, RectTransform root, Camera camera, Font font)
        {
            _context = context;
            _hero = context.Hero;
            Services.TryGet(out _input);
            _root = root;
            _camera = camera;
            _font = font;
            if (_hero == null)
            {
                return;
            }

            var go = new GameObject("HeroPanel", typeof(RectTransform));
            _panel = go.GetComponent<RectTransform>();
            _panel.SetParent(root, false);
            _panel.anchorMin = new Vector2(0.5f, 0.5f);
            _panel.anchorMax = new Vector2(0.5f, 0.5f);

            _fullWidth = Mathf.Max(MinFullWidth, (1 + CountAbilities()) * ColumnWidth);
            UiKit.CreatePanel(_panel, "Backdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Backdrop);
            _header = CreateText("Header", TextAnchor.MiddleCenter, UiKit.ReadableSize, -Padding, HeaderHeight);
            _header.color = HeaderColor;
            _state = CreateText("State", TextAnchor.MiddleCenter, UiKit.ReadableSize, -Padding - HeaderHeight, StateHeight);
            _healthFill = HeroPanelStyle.CreateHealthBar(_panel, new Vector2(Padding, -Padding - HeaderHeight - StateHeight - BarGap), new Vector2(_fullWidth - Padding * 2f, BarHeight));
            _healthBar = _healthFill.transform.parent.GetComponent<RectTransform>();

            _postButton = CreateAction(IconFactory.Get(IconType.Hero), PostTint, OnPostPressed, out _postLabel);
            for (int slot = 0; slot < _hero.Abilities.Count; slot++)
            {
                HeroAbilityState state = _hero.Abilities[slot];
                if (state == null)
                {
                    continue;
                }

                int pressed = slot;
                Button button = CreateAction(HeroAbilityHud.IconFor(state.Definition), state.Definition.Tint, HeroAbilityHud.ClickFor(_hero, pressed, _context), out Text label);
                HeroAbilityHud.AddHold(button, _hero, pressed, _context);
                _abilities.Add(new HeroAbilityButton(slot, state, button, label));
            }

            _hero.Changed += Refresh;
            _context.Changed.Subscribe(Refresh);
            _context.Wallet.Changed += OnMoneyChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_hero == null)
            {
                return;
            }

            _hero.Changed -= Refresh;
            _context.Changed.Unsubscribe(Refresh);
            _context.Wallet.Changed -= OnMoneyChanged;
        }

        // The slots that hold an ability now; one whose perk he does not own is empty.
        private int CountAbilities()
        {
            int count = 0;
            for (int i = 0; i < _hero.Abilities.Count; i++)
            {
                if (_hero.Abilities[i] != null)
                {
                    count++;
                }
            }

            return count;
        }

        private void OnMoneyChanged(int _) => Refresh();

        private bool IsFull => _context.HeroMenuPost == _hero.PostIndex;

        // In prompt mode the one icon sends the hero to the clicked post. In full mode it cycles to the next post.
        // Both go through the hero controller, which ignores them while the level is paused or a dialogue holds it.
        private void OnPostPressed()
        {
            if (IsFull)
            {
                _context.HeroPostRequested.Raise((_hero.PostIndex + 1) % _hero.PostCount);
            }
            else
            {
                _context.HeroPostRequested.Raise(_context.HeroMenuPost);
                _context.HeroMenuPost = -1;
                _context.Changed.Raise();
            }
        }

        private Button CreateAction(Sprite icon, Color tint, UnityEngine.Events.UnityAction action, out Text label)
        {
            // A gamepad keeps the focus on the panel while it stays open (TendFocus); a click leaves nothing focused.
            Button button = UiKit.CreateIconButton(_panel, icon, IconSize, () =>
            {
                action();
                if (_input == null || _input.ActiveDevice != InputDeviceKind.Gamepad)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
            });
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Destroy(button.GetComponent<LayoutElement>());
            HeroPanelStyle.Tint(button, tint);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = Bottom;
            rect.anchorMax = Bottom;
            rect.pivot = Bottom;
            rect.sizeDelta = new Vector2(IconSize, IconSize);

            label = CreateText("Label", TextAnchor.MiddleCenter, UiKit.ReadableSize, 0f, LabelHeight);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Bottom;
            labelRect.anchorMax = Bottom;
            labelRect.pivot = Bottom;
            labelRect.sizeDelta = new Vector2(ColumnWidth - 6f, LabelHeight);
            return button;
        }

        // A centred line of text hung from the top of the panel, as wide as the panel allows.
        private Text CreateText(string objectName, TextAnchor alignment, int fontSize, float top, float height)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(_panel, false);
            var text = go.AddComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = TextColor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Top;
            rect.anchorMax = Top;
            rect.pivot = Top;
            rect.anchoredPosition = new Vector2(0f, top);
            rect.sizeDelta = new Vector2(_fullWidth - Padding * 2f, height);
            return text;
        }

        private void Update()
        {
            if (_panel == null)
            {
                return;
            }

            TendFocus();
            if (!_panel.gameObject.activeSelf)
            {
                return;
            }

            // Follows the hero's spot, above it or hanging below it when it is near the top of the field.
            Vector3 stand = _hero.StandAt(Mathf.Max(0, _context.HeroMenuPost));
            Vector3 screen = _camera.WorldToScreenPoint(stand);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out Vector2 local))
            {
                return;
            }

            Vector2 half = _root.rect.size * 0.5f;
            float width = _panel.sizeDelta.x;
            float height = _panel.sizeDelta.y;
            bool above = local.y + AboveHero + height < half.y - TopReserve;
            _panel.pivot = new Vector2(0.5f, above ? 0f : 1f);
            float x = Mathf.Clamp(local.x, -half.x + width * 0.5f + Padding, half.x - width * 0.5f - Padding);
            float y = above ? local.y + AboveHero : local.y - BelowHero;
            y = Mathf.Max(y, -half.y + BottomReserve + (above ? 0f : height));
            _panel.anchoredPosition = new Vector2(x, y);

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + RefreshSeconds;
                Refresh();
            }
        }

        private void Refresh()
        {
            int post = _context.HeroMenuPost;
            bool open = post >= 0 && post < _context.HeroPostNames.Length && _context.Outcome == LevelOutcome.Running;
            _panel.gameObject.SetActive(open);
            if (!open)
            {
                return;
            }

            if (IsFull)
            {
                RefreshFull();
            }
            else
            {
                RefreshPrompt(post);
            }
        }

        // A on a hero post opens the panel, and that press still counts as "submitted this frame" for the UI, so the focus
        // waits a frame (as the tower menu's). While the panel is open the focus stays on its buttons, left and right walk
        // them, A presses one and B closes the panel; an icon that greys out (cooldown, money) keeps the focus. While the
        // pause menu, a dialogue or the codex holds the game, the focus is theirs. Closing hands a focus on us back.
        private void TendFocus()
        {
            EventSystem events = EventSystem.current;
            if (!_panel.gameObject.activeSelf)
            {
                if (_tending)
                {
                    _tending = false;
                    if (events != null && IsOurs(events.currentSelectedGameObject))
                    {
                        events.SetSelectedGameObject(null);
                    }
                }

                return;
            }

            if (!_tending)
            {
                _tending = true;
                _openedFrame = Time.frameCount;
                _lastButton = null;
            }

            if (events == null || Time.frameCount <= _openedFrame || _context.InputBlocked)
            {
                return;
            }

            GameObject current = events.currentSelectedGameObject;
            if (IsOurs(current) && current.activeInHierarchy)
            {
                _lastButton = current;
                return;
            }

            events.SetSelectedGameObject(_lastButton != null && _lastButton.activeInHierarchy ? _lastButton : _postButton.gameObject);
        }

        private bool IsOurs(GameObject candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            if (candidate == _postButton.gameObject)
            {
                return true;
            }

            foreach (HeroAbilityButton ability in _abilities)
            {
                if (candidate == ability.Button.gameObject)
                {
                    return true;
                }
            }

            return false;
        }

        // Left and right walk the visible buttons in their order on screen: the post button, then the abilities.
        private void LinkNavigation(bool full)
        {
            Selectable previous = null;
            if (_row == null)
            {
                _row = new Selectable[1 + _abilities.Count];
                _row[0] = _postButton;
                for (int i = 0; i < _abilities.Count; i++)
                {
                    _row[i + 1] = _abilities[i].Button;
                }
            }

            Selectable[] row = _row;

            int visible = full ? row.Length : 1;
            for (int i = 0; i < visible; i++)
            {
                row[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = previous,
                    selectOnRight = i + 1 < visible ? row[i + 1] : null,
                };
                previous = row[i];
            }
        }

        private void ShowAbilities(bool show)
        {
            foreach (HeroAbilityButton ability in _abilities)
            {
                ability.Button.gameObject.SetActive(show);
                ability.Label.gameObject.SetActive(show);
            }
        }

        // The visible actions stand side by side round the panel's centre line, each label centred under its icon:
        // the post button first, then the abilities. The prompt shows the post button alone, in the middle.
        private void PlaceColumns(int visible)
        {
            float first = -(visible - 1) * 0.5f * ColumnWidth;
            Place(_postButton.transform, _postLabel, first);
            for (int i = 0; i < _abilities.Count; i++)
            {
                Place(_abilities[i].Button.transform, _abilities[i].Label, first + (i + 1) * ColumnWidth);
            }
        }

        private static void Place(Transform button, Text label, float x)
        {
            ((RectTransform)button).anchoredPosition = new Vector2(x, ButtonBottom);
            label.rectTransform.anchoredPosition = new Vector2(x, LabelBottom);
        }

        private void RefreshPrompt(int post)
        {
            _panel.sizeDelta = new Vector2(PromptWidth, PromptHeight);
            _header.rectTransform.sizeDelta = new Vector2(PromptWidth - Padding * 2f, HeaderHeight);
            _header.text = _context.HeroPostNames[post];
            _state.gameObject.SetActive(false);
            _healthBar.gameObject.SetActive(false);

            _postButton.gameObject.SetActive(true);
            ShowAbilities(false);
            PlaceColumns(1);
            LinkNavigation(false);
            _postLabel.text = Loc.Format("hero.move_here", HeroNaming.Of(_context));
            _postLabel.color = TextColor;
        }

        private void RefreshFull()
        {
            _panel.sizeDelta = new Vector2(_fullWidth, FullHeight);
            _header.rectTransform.sizeDelta = new Vector2(_fullWidth - Padding * 2f, HeaderHeight);
            _header.text = _hero.Definition.DisplayName;
            _state.gameObject.SetActive(true);
            _healthBar.gameObject.SetActive(true);

            _postButton.gameObject.SetActive(true);
            ShowAbilities(true);
            PlaceColumns(1 + _abilities.Count);
            LinkNavigation(true);

            string postName = _context.HeroPostNames[_hero.PostIndex];
            if (_hero.IsDown)
            {
                int seconds = Mathf.CeilToInt(_hero.ReviveRemaining);
                _state.text = Loc.Format("hero.down_back_in", seconds / 60, seconds % 60);
                _state.color = DownColor;
            }
            else
            {
                string where = _hero.IsWalking ? Loc.Format("hero.on_the_way", postName) : Loc.Format("hero.at_post", postName);
                _state.text = Loc.Format("hero.state", where, Mathf.CeilToInt(_hero.Health.Current), Mathf.CeilToInt(_hero.Health.Max));
                _state.color = TextColor;
            }

            HeroPanelStyle.FillHealth(_healthFill, _hero.IsDown ? 0f : _hero.Health.Current / _hero.Health.Max, LowHealthFraction, MidHealthFraction);

            _postLabel.text = Loc.Get("hero.next_post");
            _postLabel.color = _hero.IsDown ? DimColor : TextColor;

            foreach (HeroAbilityButton ability in _abilities)
            {
                bool ready = _hero.CanUse(ability.Slot);
                bool affordable = HeroAbilityHud.Affordable(ability.State, _context.Wallet);
                ability.Button.interactable = ready && affordable;
                ability.Label.text = HeroAbilityHud.Label(ability.State, string.Empty);
                ability.Label.color = !ready ? DimColor : affordable ? TextColor : Unaffordable;
            }
        }
    }
}
