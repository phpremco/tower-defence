using Game.Core;
using Game.Drones;
using Game.Levels;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The base panel in the bottom-right corner, always in view: one card per drone kind with its job across the top
    /// (round 60, Remco: "not clear which drone does what"), its picture, its price and how many are out, greyed out when
    /// drone energy is short or that kind is at its limit. A click buys. The card holding the focus, or else the one
    /// under the mouse, is described in a box over the panel: the drone's name, what it does and what it costs.
    /// Across the top of the panel runs the energy bar (round 88t): drones are paid with drone energy, which builds
    /// up by itself during the level, never with money; a notch on the bar marks the price of each kind.
    /// On a gamepad, confirming on the base's doorstep focuses the panel (the stick then walks the cards, A buys,
    /// B leaves), which is what <see cref="LevelContext.BaseMenuOpen"/> means. Only reads LevelContext.
    /// A level that offers no drones yet shows no panel. While a dialogue that introduces a drone kind plays (and for a
    /// while after, until that kind is bought) its card is framed in a pulsing light with a "NEW" tag across its top.
    /// On top of the panel stands the strip that says what each drone out is doing (<see cref="DroneStatusView"/>, round 88g).
    /// </summary>
    public sealed class BaseMenuView : MonoBehaviour
    {
        private const float CardWidth = 128f;
        private const float CardHeight = 124f;
        private const float CardGap = 8f;
        private const float LabelHeight = 46f;
        private const float HeaderHeight = 36f;
        private const int LabelSize = 20;
        private const int HeaderSize = 22;
        private const float Padding = 10f;
        private const float RightMargin = 20f;
        private const float AboveBottomBar = 164f;
        private const float PictureScale = 2.6f;
        private const float PictureLift = 0.55f;
        // The job across the top of a card, in the drone's own colour lifted towards white so it reads on the card tint.
        private const float RoleBand = 34f;
        private const float RoleInset = 4f;
        private const float RoleLift = 0.4f;
        // The description box over the panel: its gap to the panel, its inner padding and the room the text wraps in.
        private const float DescriptionGap = 8f;
        private const float DescriptionPadding = 12f;
        private const float IconInset = 12f;
        private static readonly Color DescriptionBackdrop = new Color(0.04f, 0.08f, 0.16f, 0.94f);
        private static readonly Color TextColor = new Color(0.9f, 0.95f, 1f);
        private static readonly Color HeaderColor = new Color(0.7f, 0.8f, 0.95f);
        private static readonly Color Unavailable = new Color(0.5f, 0.5f, 0.55f);
        private static readonly Color CardTint = new Color(0.16f, 0.26f, 0.42f);
        private static readonly Color Backdrop = new Color(0.05f, 0.09f, 0.18f, 0.9f);

        // The energy bar across the top of the panel: the colony's cool cyan, never the gold of money.
        private const float EnergyRow = 34f;
        private const float EnergyGap = 6f;
        private const float EnergyNotchWidth = 3f;
        // A notch is a tick on the bar's floor, so it never runs through the number.
        private const float EnergyNotchHeight = 0.3f;
        private const int EnergySize = 22;
        private static readonly Color EnergyColour = new Color(0.45f, 0.92f, 1f);
        private static readonly Color EnergyFill = new Color(0.1f, 0.46f, 0.68f);
        private static readonly Color EnergyBack = new Color(0.03f, 0.06f, 0.12f);
        private static readonly Color EnergyNotch = new Color(0.8f, 0.95f, 1f, 0.75f);
        private static readonly Color EnergyTextShade = new Color(0f, 0f, 0f, 0.85f);

        // The introduction highlight: signal yellow like the colony's markings, breathing so it catches the eye.
        private const float HighlightLingerSeconds = 15f;
        private const float HighlightPulseRate = 4f;
        private const float HighlightMinAlpha = 0.35f;
        private const float HighlightPad = 7f;
        private const float NewTagHeight = 32f;
        private const int NewTagSize = 20;
        private static readonly Color HighlightColour = new Color(1f, 0.82f, 0.25f);

        private LevelContext _context;
        private RectTransform _root;
        private Font _font;
        private RectTransform _panel;

        /// <summary>The drones panel in the bottom-right corner, for the HUD keep-out.</summary>
        public RectTransform Panel => _panel;
        private DroneButton[] _buttons;
        private Text _header;
        private RectTransform _description;
        private Text _descriptionText;
        private int _described = -1;
        private bool _wasFocused;
        private bool _tending;
        private int _openedFrame;
        private GameObject _lastCard;
        private DroneStatusView _status;
        private float _descriptionLift;
        private RectTransform _energyFill;
        private Text _energyText;
        private int _energyShown = -1;
        private bool _energyNamed;
        private string _energyHex;
        private string _shortHex;

        /// <summary>The energy readout on the bar, for checks.</summary>
        public string EnergyReadout => _energyText != null ? _energyText.text : string.Empty;

        /// <summary>The card of a drone kind, for checks; null when the level does not offer it.</summary>
        public Button CardOf(DroneDefinition drone)
        {
            for (int i = 0; _buttons != null && i < _buttons.Length; i++)
            {
                if (_buttons[i].Drone == drone)
                {
                    return _buttons[i].Button;
                }
            }

            return null;
        }

        /// <summary>The strip over the panel that shows what every drone out is doing, for the HUD keep-out.</summary>
        public RectTransform StatusPanel => _status != null ? _status.Panel : null;

        private struct DroneButton
        {
            public DroneDefinition Drone;
            public Button Button;
            public Text Label;
            public Image Highlight;
            public Text NewTag;
            public Text Role;
            public PointerHover Hover;

            /// <summary>Unscaled time until which the card stays lit; zero when it was never introduced.</summary>
            public float HighlightUntil;
        }

        public void Initialize(LevelContext context, RectTransform root, Camera camera, Font font)
        {
            _context = context;
            _root = root;
            _font = font;
            Build();
            _context.Changed.Subscribe(Refresh);
            _context.DronesChanged.Subscribe(Refresh);
            _context.DroneEnergy.Changed += OnEnergyChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_context == null)
            {
                return;
            }

            _context.Changed.Unsubscribe(Refresh);
            _context.DronesChanged.Unsubscribe(Refresh);
            _context.DroneEnergy.Changed -= OnEnergyChanged;
        }

        private void OnEnergyChanged(int _) => Refresh();

        private void Build()
        {
            DroneDefinition[] drones = _context.Level.Drones;
            float width = drones.Length * CardWidth + Mathf.Max(0, drones.Length - 1) * CardGap + Padding * 2f;
            float height = EnergyRow + EnergyGap + HeaderHeight + CardHeight + LabelHeight + Padding * 2f;

            var go = new GameObject("BasePanel", typeof(RectTransform));
            _panel = go.GetComponent<RectTransform>();
            _panel.SetParent(_root, false);
            _panel.anchorMin = new Vector2(1f, 0f);
            _panel.anchorMax = new Vector2(1f, 0f);
            _panel.pivot = new Vector2(1f, 0f);
            _panel.anchoredPosition = new Vector2(-RightMargin, AboveBottomBar);
            _panel.sizeDelta = new Vector2(width, height);

            UiKit.CreatePanel(_panel, "Backdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Backdrop);
            _header = CreateLabel(new Vector2(0f, 1f), new Vector2(Padding, -Padding - EnergyRow - EnergyGap - HeaderHeight * 0.5f), TextAnchor.MiddleLeft, new Vector2(width - Padding * 2f, HeaderHeight), Mathf.Max(HeaderSize, UiKit.ReadableSize));
            _header.rectTransform.pivot = new Vector2(0f, 0.5f);
            _header.text = Loc.Get("base.drones_header");
            _header.color = HeaderColor;
            BuildDescription(width);
            BuildEnergy(drones);

            _buttons = new DroneButton[drones.Length];
            for (int i = 0; i < drones.Length; i++)
            {
                _buttons[i] = CreateDroneButton(drones[i], Padding + i * (CardWidth + CardGap));
            }

            // The stick walks the cards left and right once the panel has focus.
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].Button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? _buttons[i - 1].Button : null,
                    selectOnRight = i + 1 < _buttons.Length ? _buttons[i + 1].Button : null,
                };
            }

            BuildStatus(drones);
        }

        // The energy bar (round 88t): a dark trough across the top of the panel, a blue fill up to what is in store, a
        // tick at the price of each kind, and the number in the middle (with the word when the panel is wide enough).
        private void BuildEnergy(DroneDefinition[] drones)
        {
            _energyHex = ColorUtility.ToHtmlStringRGB(EnergyColour);
            _shortHex = ColorUtility.ToHtmlStringRGB(Unavailable);
            Image back = Plain(_panel, "Energy", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(Padding, -Padding - EnergyRow), new Vector2(-Padding, -Padding), EnergyBack);
            Image fill = Plain(back.rectTransform, "Fill", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero, EnergyFill);
            _energyFill = fill.rectTransform;
            int cap = _context.DroneEnergy.Cap;
            for (int i = 0; i < drones.Length && cap > 0; i++)
            {
                float at = Mathf.Clamp01(drones[i].EnergyCost / (float)cap);
                Plain(back.rectTransform, "Price", new Vector2(at, 0f), new Vector2(at, EnergyNotchHeight), new Vector2(-EnergyNotchWidth * 0.5f, 0f), new Vector2(EnergyNotchWidth * 0.5f, 0f), EnergyNotch);
            }

            var go = new GameObject("Readout", typeof(RectTransform));
            go.transform.SetParent(back.rectTransform, false);
            _energyText = go.AddComponent<Text>();
            _energyText.font = _font;
            _energyText.fontSize = Mathf.Max(EnergySize, UiKit.ReadableSize);
            _energyText.alignment = TextAnchor.MiddleCenter;
            _energyText.color = EnergyColour;
            _energyText.fontStyle = FontStyle.Bold;
            _energyText.raycastTarget = false;
            _energyText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _energyText.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rect = _energyText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Shadow shade = go.AddComponent<Shadow>();
            shade.effectColor = EnergyTextShade;
            // One card leaves room for the number alone; its description says what the number is.
            _energyNamed = drones.Length > 1;
        }

        // A flat block of colour: the skin's panel sprite is a dark plate, which would swallow the bar's fill.
        private static Image Plain(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color colour)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.color = colour;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = anchorMin;
            image.rectTransform.anchorMax = anchorMax;
            image.rectTransform.offsetMin = offsetMin;
            image.rectTransform.offsetMax = offsetMax;
            return image;
        }

        private void RefreshEnergy()
        {
            int stored = _context.DroneEnergy.Stored;
            if (stored == _energyShown)
            {
                return;
            }

            _energyShown = stored;
            _energyFill.anchorMax = new Vector2(_context.DroneEnergy.Fill, 1f);
            _energyText.text = _energyNamed ? Loc.Format("base.energy", stored) : Loc.Format("base.energy_short", stored);
        }

        // One chip per drone out, over the card of its kind (round 88g).
        private void BuildStatus(DroneDefinition[] drones)
        {
            var cards = new Button[drones.Length];
            var columns = new float[drones.Length];
            for (int i = 0; i < drones.Length; i++)
            {
                cards[i] = _buttons[i].Button;
                columns[i] = Padding + i * (CardWidth + CardGap);
            }

            _status = gameObject.AddComponent<DroneStatusView>();
            _status.Initialize(_context, _panel, drones, cards, columns, CardWidth);
        }

        private DroneButton CreateDroneButton(DroneDefinition drone, float x)
        {
            // Built before the card so it draws behind it: only the rim around the card shows.
            Image highlight = UiKit.CreatePanel(_panel, "Highlight", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, HighlightColour);
            RectTransform glow = highlight.rectTransform;
            glow.pivot = Vector2.zero;
            glow.anchoredPosition = new Vector2(x - HighlightPad, Padding + LabelHeight - HighlightPad);
            glow.sizeDelta = new Vector2(CardWidth + HighlightPad * 2f, CardHeight + HighlightPad * 2f);
            highlight.raycastTarget = false;
            highlight.gameObject.SetActive(false);

            Button button = UiKit.CreateIconButton(_panel, null, CardHeight, () => OnClicked(drone));
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(x, Padding + LabelHeight);
            rect.sizeDelta = new Vector2(CardWidth, CardHeight);
            Destroy(button.GetComponent<LayoutElement>());

            UiKit.UseTint(button);
            ColorBlock colors = button.colors;
            colors.normalColor = CardTint;
            colors.highlightedColor = Color.Lerp(CardTint, Color.white, 0.35f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Color.white;
            colors.disabledColor = new Color(0.12f, 0.12f, 0.14f);
            button.colors = colors;

            // The card shows the drone itself, rendered once from its model like the tower cards.
            var icon = button.transform.Find("Icon").GetComponent<Image>();
            icon.enabled = false;
            // The picture keeps clear of the job band across the top of the card.
            icon.rectTransform.offsetMax = new Vector2(-IconInset, -RoleBand);
            ModelIconRenderer.Request(drone, stage => BuildPicture(stage, drone), sprite =>
            {
                if (icon != null)
                {
                    icon.sprite = sprite;
                    icon.enabled = true;
                }
            });

            var entry = new DroneButton { Drone = drone, Button = button, Highlight = highlight, Hover = button.gameObject.AddComponent<PointerHover>() };
            entry.Role = CreateRole(rect, drone);
            entry.Label = CreateLabel(new Vector2(0f, 0f), new Vector2(x + CardWidth * 0.5f, Padding + LabelHeight * 0.5f), TextAnchor.MiddleCenter, new Vector2(CardWidth + CardGap, LabelHeight), Mathf.Max(LabelSize, UiKit.ReadableSize));
            entry.NewTag = CreateLabel(new Vector2(0f, 0f), new Vector2(x + CardWidth * 0.5f, Padding + LabelHeight + CardHeight + HeaderHeight * 0.5f), TextAnchor.MiddleCenter, new Vector2(CardWidth, NewTagHeight), Mathf.Max(NewTagSize, UiKit.ReadableSize));
            entry.NewTag.text = Loc.Get("base.new_tag");
            entry.NewTag.color = HighlightColour;
            entry.NewTag.fontStyle = FontStyle.Bold;
            entry.NewTag.gameObject.SetActive(false);
            return entry;
        }

        // Polled, because the dialogue player has no "started" event and a card must light up the frame its introduction
        // shows. No allocations: the current dialogue is compared against each card's drone.
        private void Update()
        {
            if (_buttons == null || _buttons.Length == 0)
            {
                return;
            }

            TendFocus();

            DialogueDefinition current = _context.Dialogue != null ? _context.Dialogue.Current : null;
            float now = Time.unscaledTime;
            float pulse = Mathf.Lerp(HighlightMinAlpha, 1f, 0.5f + 0.5f * Mathf.Sin(now * HighlightPulseRate));
            bool anyLit = false;
            for (int i = 0; i < _buttons.Length; i++)
            {
                // Lit while the introduction talks about it, then until the player buys one or the linger runs out.
                bool introducing = current != null && current.Introduces(_buttons[i].Drone);
                if (introducing)
                {
                    _buttons[i].HighlightUntil = now + HighlightLingerSeconds;
                }

                bool lit = introducing || (now < _buttons[i].HighlightUntil && _context.ActiveDrones(_buttons[i].Drone) == 0);
                if (!lit)
                {
                    _buttons[i].HighlightUntil = 0f;
                }

                SetHighlight(_buttons[i], lit, pulse);
                anyLit |= lit;
            }

            // A lit card's NEW tag stands in the header band over it, so the title steps aside while one shows.
            _header.enabled = !anyLit;
            // The description stands over the status strip, however many rows that has right now.
            if (!Mathf.Approximately(_descriptionLift, _status.Height))
            {
                _descriptionLift = _status.Height;
                _description.anchoredPosition = new Vector2(0f, DescriptionGap + _descriptionLift);
            }

            Describe(DescribedCard());
        }

        private static void SetHighlight(DroneButton entry, bool lit, float pulse)
        {
            if (entry.Highlight.gameObject.activeSelf != lit)
            {
                entry.Highlight.gameObject.SetActive(lit);
                entry.NewTag.gameObject.SetActive(lit);
            }

            if (lit)
            {
                Color colour = HighlightColour;
                colour.a = pulse;
                entry.Highlight.color = colour;
            }
        }

        // The drone's job in one word across the top band of its card.
        private Text CreateRole(RectTransform card, DroneDefinition drone)
        {
            Text role = UiKit.CreateFixedText(card, drone.Role, UiKit.ReadableSize, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -RoleInset), new Vector2(CardWidth - RoleInset * 2f, RoleBand - RoleInset));
            UiKit.KeepReadable(role);
            role.rectTransform.pivot = new Vector2(0.5f, 1f);
            role.color = Color.Lerp(drone.Color, Color.white, RoleLift);
            role.fontStyle = FontStyle.Bold;
            role.raycastTarget = false;
            return role;
        }

        // The box over the panel that says what the focused or pointed card's drone does; hidden while no card is.
        private void BuildDescription(float width)
        {
            var go = new GameObject("Description", typeof(RectTransform));
            _description = go.GetComponent<RectTransform>();
            _description.SetParent(_panel, false);
            _description.anchorMin = new Vector2(0f, 1f);
            _description.anchorMax = new Vector2(1f, 1f);
            _description.pivot = new Vector2(0.5f, 0f);
            _description.anchoredPosition = new Vector2(0f, DescriptionGap);
            _description.sizeDelta = Vector2.zero;
            var backdrop = go.AddComponent<Image>();
            backdrop.color = DescriptionBackdrop;
            backdrop.raycastTarget = false;
            var layout = go.AddComponent<VerticalLayoutGroup>();
            int padding = Mathf.RoundToInt(DescriptionPadding);
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            go.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(_description, false);
            _descriptionText = textGo.AddComponent<Text>();
            _descriptionText.font = UiKit.BodyFont;
            _descriptionText.fontSize = Mathf.Max(LabelSize, UiKit.ReadableSize);
            _descriptionText.color = TextColor;
            _descriptionText.alignment = TextAnchor.UpperLeft;
            _descriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _descriptionText.verticalOverflow = VerticalWrapMode.Overflow;
            _descriptionText.supportRichText = true;
            _descriptionText.raycastTarget = false;
            go.SetActive(false);
        }

        // The card holding the gamepad or keyboard focus, else the one under the mouse; -1 for none.
        private int DescribedCard()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            for (int i = 0; i < _buttons.Length; i++)
            {
                if (selected == _buttons[i].Button.gameObject)
                {
                    return i;
                }
            }

            for (int i = 0; i < _buttons.Length; i++)
            {
                if (_buttons[i].Hover.Hovered)
                {
                    return i;
                }
            }

            return -1;
        }

        // Rewritten only when another card is described, so a held focus costs nothing per frame.
        private void Describe(int card)
        {
            if (card == _described)
            {
                return;
            }

            _described = card;
            _description.gameObject.SetActive(card >= 0);
            if (card < 0)
            {
                return;
            }

            DroneDefinition drone = _buttons[card].Drone;
            _descriptionText.text = Loc.Format("base.drone_description", ColorUtility.ToHtmlStringRGB(_buttons[card].Role.color), drone.DisplayName, drone.Summary)
                + (drone.Kind == DroneKind.Harvest ? "\n" + Loc.Get("base.drone_deep_ore") : string.Empty)
                + "\n" + Loc.Format("base.drone_energy_price", _energyHex, drone.EnergyCost);
        }

        // Drones are small, so the picture blows them up and lifts them into the frame the renderer uses for towers.
        private static GameObject BuildPicture(Transform stage, DroneDefinition drone)
        {
            GameObject root = DroneModelBuilder.BuildDisplay(stage, drone).Root;
            root.transform.localScale = Vector3.one * PictureScale;
            root.transform.localPosition = Vector3.up * PictureLift;
            root.transform.localRotation = Quaternion.Euler(18f, 35f, 0f);
            return root;
        }

        private void OnClicked(DroneDefinition drone)
        {
            _context.DroneRequested.Raise(drone);
            if (!_context.BaseMenuOpen)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private Text CreateLabel(Vector2 anchor, Vector2 position, TextAnchor alignment, Vector2 size, int fontSize)
        {
            var go = new GameObject("Label", typeof(RectTransform));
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
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private void Refresh()
        {
            bool running = _context.Outcome == LevelOutcome.Running;
            _panel.gameObject.SetActive(running && _buttons.Length > 0);
            if (!running)
            {
                return;
            }

            RefreshEnergy();
            for (int i = 0; i < _buttons.Length; i++)
            {
                Refresh(_buttons[i]);
            }

            bool focused = _context.BaseMenuOpen;
            if (!focused && _wasFocused)
            {
                ReleaseFocus();
            }

            _wasFocused = focused;
        }

        private void Refresh(DroneButton entry)
        {
            int active = _context.ActiveDrones(entry.Drone);
            int max = _context.MaxDrones(entry.Drone);
            bool full = active >= max;
            bool affordable = _context.DroneEnergy.CanAfford(entry.Drone.EnergyCost);
            entry.Button.interactable = _context.CanLaunch(entry.Drone);
            // The picture names the drone; the label only carries what changes: the price (in the energy bar's cyan
            // once the store holds it, grey until then) and how many are out.
            string hex = affordable ? _energyHex : _shortHex;
            entry.Label.text = full ? Loc.Format("base.drone_count_full", active, max) : Loc.Format("base.drone_count", entry.Drone.EnergyCost, active, max, hex);
            // Grey when the limit is reached or the energy is still short: the card waits, nothing is wrong.
            entry.Label.color = full || !affordable ? Unavailable : TextColor;
        }

        // A on the base doorstep opens the panel, and that press still counts as "submitted this frame" for the UI: a card
        // focused in the same frame was bought at once. The focus waits for the next frame. After that it stays on the
        // panel while it is open: a card that greys out under it (the last drone of its kind bought) drops the focus, and
        // it goes back to that card. While the pause menu, a dialogue or the codex holds the game, the focus is theirs.
        private void TendFocus()
        {
            if (!_context.BaseMenuOpen)
            {
                _tending = false;
                return;
            }

            // The opening is noticed here rather than in Refresh, so the frame count is right however the panel was opened.
            if (!_tending)
            {
                _tending = true;
                _openedFrame = Time.frameCount;
                _lastCard = null;
            }

            EventSystem events = EventSystem.current;
            if (events == null || Time.frameCount <= _openedFrame || _context.InputBlocked)
            {
                return;
            }

            GameObject current = events.currentSelectedGameObject;
            if (IsCard(current))
            {
                _lastCard = current;
            }
            else if (_lastCard != null && _lastCard.activeInHierarchy)
            {
                events.SetSelectedGameObject(_lastCard);
            }
            else
            {
                FocusFirstAvailable();
            }
        }

        private bool IsCard(GameObject candidate)
        {
            if (candidate == null || !candidate.activeInHierarchy)
            {
                return false;
            }

            // A chip of the status strip is part of the panel: the stick may rest on it.
            if (_status.IsChip(candidate))
            {
                return true;
            }

            for (int i = 0; i < _buttons.Length; i++)
            {
                if (candidate == _buttons[i].Button.gameObject)
                {
                    return true;
                }
            }

            return false;
        }

        private void FocusFirstAvailable()
        {
            Button first = null;
            for (int i = 0; i < _buttons.Length; i++)
            {
                if (first == null || (!first.interactable && _buttons[i].Button.interactable))
                {
                    first = _buttons[i].Button;
                }
            }

            if (first != null)
            {
                UiKit.Select(first);
            }
        }

        private void ReleaseFocus()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (_status.IsChip(selected))
            {
                EventSystem.current.SetSelectedGameObject(null);
                return;
            }

            for (int i = 0; i < _buttons.Length; i++)
            {
                if (selected == _buttons[i].Button.gameObject)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                    return;
                }
            }
        }
    }
}
