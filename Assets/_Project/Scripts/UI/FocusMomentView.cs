using System;
using System.Collections.Generic;
using Game.Core;
using Game.Levels;
using Game.Platform;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// What a focus moment (<see cref="FocusDirector"/>) looks like on the screen: the HUD steps aside, two dark bars
    /// say "watch, do not play", a sheet keeps clicks off the HUD and the field meanwhile, and the skip button shows
    /// the key or button of the device in use. Nothing to select: Cancel skips on every device. S5 P2: a moment that asks
    /// for it (a boss's travel scene) is skipped by any button of any device; the director keeps the guard.
    /// </summary>
    public sealed class FocusMomentView : MonoBehaviour
    {
        private const float BarHeight = 110f;
        private const float SlideSeconds = 0.35f;
        private const float ButtonWidth = 260f;
        private const float ButtonMargin = 28f;
        private const float Beyond = 400f;
        private static readonly Color BarColour = new Color(0.01f, 0.015f, 0.03f, 0.94f);

        private FocusDirector _focus;
        private IInputProvider _input;
        private GameObject _root;
        private RectTransform _top;
        private RectTransform _bottom;
        private Button _skip;
        private float _shown;
        private IDisposable _anyButton;
        private readonly List<CanvasGroup> _hud = new List<CanvasGroup>();

        /// <summary>Does nothing in a level that shows no moments (a bot, a tool).</summary>
        public void Initialize(LevelContext context, RectTransform safe, IInputProvider input)
        {
            enabled = false;
            if (context.Focus == null)
            {
                return;
            }

            _focus = context.Focus;
            _input = input;
            Build(safe);
            _focus.ActiveChanged += OnActiveChanged;
            _input.ActiveDeviceChanged += LabelSkip;
        }

        private void OnDestroy()
        {
            if (_focus != null)
            {
                _focus.ActiveChanged -= OnActiveChanged;
                _input.ActiveDeviceChanged -= LabelSkip;
            }

            StopListening();
        }

        private void StopListening()
        {
            _anyButton?.Dispose();
            _anyButton = null;
        }

        private void Build(RectTransform safe)
        {
            // Past the safe area on every side, so the bars and the sheet reach the edges of the screen.
            var sheet = new GameObject("FocusMoment", typeof(RectTransform)).AddComponent<Image>();
            sheet.color = Color.clear;
            RectTransform sheetRect = sheet.rectTransform;
            sheetRect.SetParent(safe, false);
            sheetRect.anchorMin = Vector2.zero;
            sheetRect.anchorMax = Vector2.one;
            sheetRect.offsetMin = new Vector2(-Beyond, -Beyond);
            sheetRect.offsetMax = new Vector2(Beyond, Beyond);
            _root = sheet.gameObject;
            _top = Bar("Top", 1f);
            _bottom = Bar("Bottom", 0f);
            _skip = UiKit.CreateButton(_bottom, string.Empty, _focus.Skip);
            // Never selected: Cancel is the skip of every device, and the HUD keeps the focus it had.
            _skip.navigation = new Navigation { mode = Navigation.Mode.None };
            var rect = (RectTransform)_skip.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-Beyond - ButtonMargin, -BarHeight * 0.5f);
            rect.sizeDelta = new Vector2(ButtonWidth, UiKit.ButtonHeight);
            LabelSkip();
            _root.SetActive(false);
            HoldHud(safe);
        }

        // Every panel made before this one (the pause menu and what may open over the moment come after it). A panel
        // that fades by a group of its own is left alone.
        private void HoldHud(RectTransform safe)
        {
            for (int i = 0; i < _root.transform.GetSiblingIndex(); i++)
            {
                GameObject panel = safe.GetChild(i).gameObject;
                if (!panel.TryGetComponent(out CanvasGroup _))
                {
                    _hud.Add(panel.AddComponent<CanvasGroup>());
                }
            }
        }

        // A bar runs on past the screen's edge by the sheet's overhang.
        private RectTransform Bar(string label, float edge)
        {
            var image = new GameObject(label, typeof(RectTransform)).AddComponent<Image>();
            image.color = BarColour;
            image.raycastTarget = false;
            RectTransform bar = image.rectTransform;
            bar.SetParent(_root.transform, false);
            bar.anchorMin = new Vector2(0f, edge);
            bar.anchorMax = new Vector2(1f, edge);
            bar.pivot = new Vector2(0.5f, edge);
            bar.sizeDelta = new Vector2(0f, BarHeight + Beyond);
            return bar;
        }

        private void LabelSkip() => UiKit.SetLabel(_skip, UiKit.Keyed(_input.PromptFor(GameAction.Cancel), Loc.Get("dialogue.button_skip")));

        private void OnActiveChanged(bool active)
        {
            _shown = 0f;
            _root.SetActive(active);
            enabled = active;
            StopListening();
            if (active)
            {
                // Only a press after the moment took the screen: a button already down is no press.
                _anyButton = InputSystem.onAnyButtonPress.Call(_ => _focus.SkipByButton());
            }

            for (int i = 0; i < _hud.Count; i++)
            {
                if (_hud[i] != null)
                {
                    _hud[i].alpha = active ? 0f : 1f;
                }
            }

            Slide();
        }

        private void Update()
        {
            _shown = Mathf.MoveTowards(_shown, 1f, _focus.DeltaTime / SlideSeconds);
            Slide();
        }

        private void Slide()
        {
            float hidden = BarHeight * (1f - Mathf.SmoothStep(0f, 1f, _shown));
            _top.anchoredPosition = new Vector2(0f, hidden);
            _bottom.anchoredPosition = new Vector2(0f, -hidden);
        }
    }
}
