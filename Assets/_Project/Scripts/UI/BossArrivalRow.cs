using Game.Core;
using Game.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The line under the next-wave preview that tells how the wave's boss comes when it does not walk in (round PT2):
    /// an arrow from the middle of the field to the place, and the words, such as a boss out of the lava. It draws
    /// <see cref="BossApproach"/> as it is, so it says what the alarm's marker then points at, and takes no input.
    /// </summary>
    public sealed class BossArrivalRow
    {
        private const float Height = 42f;
        private const float Inset = 8f;
        private const float ArrowSize = 34f;
        private const float Gap = 8f;
        private static readonly Color Warning = new Color(1f, 0.62f, 0.5f);
        private static readonly Color Fill = new Color(0.24f, 0.06f, 0.07f, 0.97f);

        private readonly LevelDefinition _level;
        private readonly Camera _camera;
        private readonly RectTransform _root;
        private readonly RectTransform _arrow;
        private readonly Text _text;

        /// <param name="camera">The field's camera, for the direction of the arrow; null points it by the grid.</param>
        public BossArrivalRow(LevelDefinition level, RectTransform parent, Font font, Camera camera)
        {
            _level = level;
            _camera = camera;
            _root = UiKit.CreatePanel(parent, "BossArrival", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, Fill).rectTransform;
            _root.pivot = new Vector2(0f, 1f);

            var arrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>();
            arrow.transform.SetParent(_root, false);
            arrow.sprite = IconFactory.Get(IconType.Arrow);
            arrow.color = Warning;
            arrow.raycastTarget = false;
            _arrow = arrow.rectTransform;
            _arrow.anchorMin = _arrow.anchorMax = new Vector2(0f, 0.5f);
            _arrow.sizeDelta = new Vector2(ArrowSize, ArrowSize);
            _arrow.anchoredPosition = new Vector2(Inset + ArrowSize * 0.5f, 0f);

            _text = new GameObject("Words", typeof(RectTransform)).AddComponent<Text>();
            _text.transform.SetParent(_root, false);
            _text.font = font;
            _text.fontSize = UiKit.ReadableSize;
            _text.alignment = TextAnchor.MiddleLeft;
            _text.color = Warning;
            _text.raycastTarget = false;
            _text.horizontalOverflow = HorizontalWrapMode.Overflow;
            _text.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform words = _text.rectTransform;
            words.anchorMin = words.anchorMax = words.pivot = new Vector2(0f, 0.5f);
            words.anchoredPosition = new Vector2(Inset + ArrowSize + Gap, 0f);
            _root.gameObject.SetActive(false);
        }

        /// <summary>True while the line is on screen.</summary>
        public bool Visible => _root.gameObject.activeSelf;

        /// <summary>The words it shows.</summary>
        public string Words => _text.text;

        /// <summary>Shows the line for a boss that does not walk in, and hides it for any other wave.</summary>
        public void Show(BossApproach approach)
        {
            _root.gameObject.SetActive(approach.IsTold);
            if (!approach.IsTold)
            {
                return;
            }

            Vector2 direction = RoadSplitStrip.ScreenDirection(_level, _camera, approach.Point);
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            _text.text = Loc.Get(KeyOf(approach));
            float width = _text.preferredWidth;
            _text.rectTransform.sizeDelta = new Vector2(width, Height);
            _root.sizeDelta = new Vector2(Inset + ArrowSize + Gap + width + Inset, Height);
        }

        /// <summary>Puts the line's top left corner at this place under the preview's top left corner (y down is negative).</summary>
        public void Place(float x, float y) => _root.anchoredPosition = new Vector2(x, y);

        private static string KeyOf(BossApproach approach)
        {
            if (approach.Way != BossWayIn.Pool)
            {
                return "hud.boss_from_ground";
            }

            switch (approach.Liquid)
            {
                case TerrainKind.Lava:
                    return "hud.boss_from_lava";
                case TerrainKind.Ice:
                    return "hud.boss_from_ice";
                case TerrainKind.Bog:
                    return "hud.boss_from_bog";
                case TerrainKind.Quicksand:
                    return "hud.boss_from_quicksand";
                default:
                    return "hud.boss_from_water";
            }
        }
    }
}
