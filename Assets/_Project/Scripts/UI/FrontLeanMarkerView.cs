using System.Collections.Generic;
using Game.Core;
using Game.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The pulse at the entrance of the road the next wave leans on (round 88m): while the countdown to a leaning wave
    /// runs, a ring ripples out from where that road's walkers will come in, with the word over it; an arrow at the
    /// screen edge points there while the entrance is out of view. It says the same as the heavy row of the next-wave
    /// preview, on the field. It takes no input and goes when the wave starts.
    /// </summary>
    public sealed class FrontLeanMarkerView : MonoBehaviour
    {
        private const float EdgeMargin = 90f;
        private const float ArrowSize = 56f;
        private const float RingSize = 96f;
        private const float RingGrowth = 1.6f;
        private const float RingSeconds = 1.2f;
        private const float LabelWidth = 280f;
        private const float LabelHeight = 40f;
        private const float LabelGap = 56f;
        private const int LabelSize = 28;
        private const float MarkerLift = 0.5f;

        /// <summary>The colour of the heavy front in the HUD: the preview's heavy row wears it too.</summary>
        public static readonly Color Heavy = new Color(1f, 0.9f, 0.42f);

        private readonly List<int> _roads = new List<int>();
        private LevelContext _context;
        private Camera _camera;
        private RectTransform _area;
        private HudKeepOut _keepOut;
        private Canvas _canvas;
        private RectTransform _arrow;
        private RectTransform _ring;
        private Image _ringImage;
        private RectTransform _label;
        private WaveDefinition _wave;
        private Vector3 _target;
        private bool _leans;

        /// <summary>True while the pulse shows, on the field or as the edge arrow (for probes and tests).</summary>
        public bool Showing => _arrow != null && (_arrow.gameObject.activeSelf || _ring.gameObject.activeSelf);

        /// <summary>The entrance the pulse marks, in the world; meaningful while <see cref="Showing"/>.</summary>
        public Vector3 Target => _target;

        public void Initialize(LevelContext context, RectTransform root, Camera camera, HudKeepOut keepOut)
        {
            _context = context;
            _camera = camera;
            _area = root;
            _keepOut = keepOut;
            _canvas = root.GetComponentInParent<Canvas>().rootCanvas;
            FrontSplit.Roads(context.Level, _roads);

            _ringImage = CreateIcon(root, "FrontLeanRing", IconType.Ring, RingSize);
            _ring = _ringImage.rectTransform;
            _arrow = CreateIcon(root, "FrontLeanArrow", IconType.Arrow, ArrowSize).rectTransform;
            Text text = UiKit.CreateFixedText(root, Loc.Get("hud.lean_marker"), LabelSize, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LabelWidth, LabelHeight));
            text.color = Heavy;
            text.raycastTarget = false;
            _label = text.rectTransform;
            keepOut.AddMarker(_arrow);
            keepOut.AddMarker(_label);
            Show(false, false);
        }

        private static Image CreateIcon(RectTransform root, string name, IconType type, float size)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(root, false);
            image.sprite = IconFactory.Get(type);
            image.color = Heavy;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        private void LateUpdate()
        {
            // A level with one entrance never leans: nothing to read.
            if (_context == null || _roads.Count < 2)
            {
                return;
            }

            // S5: a wave a squall hides (LevelEventKind.Whiteout) is no wave to the marker: it reads the context's gate.
            WaveDefinition wave = _context.PreviewWave;
            if (wave != _wave)
            {
                _wave = wave;
                int lean = FrontSplit.LeanOf(wave);
                _leans = _roads.Contains(lean);
                _target = _leans ? FrontSplit.EntranceOf(_context.Level, lean) : Vector3.zero;
            }

            // Only in the countdown: while the wave before it still spawns, the field belongs to that wave.
            if (!_leans || _context.NextWaveCountdown <= 0f || _context.Outcome != LevelOutcome.Running || _context.BriefingPending || _context.ReconPending)
            {
                Show(false, false);
                return;
            }

            Place();
        }

        private void Place()
        {
            Vector3 screen = _camera.WorldToScreenPoint(_target + Vector3.up * MarkerLift);
            // A still may draw the HUD through a camera: the point is read the way the canvas is drawn.
            Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, screen, uiCamera, out Vector2 local);
            Rect inner = _area.rect;
            inner.xMin += EdgeMargin;
            inner.xMax -= EdgeMargin;
            inner.yMin += EdgeMargin;
            inner.yMax -= EdgeMargin;
            bool inView = screen.z > 0f && inner.Contains(local);
            if (inView)
            {
                // Real seconds, so the pulse reads the same at any game speed and while the clock is held.
                float phase = Mathf.Repeat(Time.unscaledTime / RingSeconds, 1f);
                _ring.anchoredPosition = local;
                _ring.localScale = Vector3.one * Mathf.Lerp(1f, RingGrowth, phase);
                Color colour = Heavy;
                colour.a = 1f - phase;
                _ringImage.color = colour;
                _label.anchoredPosition = local + Vector2.up * LabelGap;
                Show(false, true);
            }
            else
            {
                Vector2 direction = screen.z > 0f ? local - inner.center : inner.center - local;
                if (direction.sqrMagnitude < 1f)
                {
                    direction = Vector2.up;
                }

                float reach = Mathf.Min(inner.width * 0.5f / Mathf.Max(0.001f, Mathf.Abs(direction.x)), inner.height * 0.5f / Mathf.Max(0.001f, Mathf.Abs(direction.y)));
                Vector2 edge = inner.center + direction * reach;
                _arrow.anchoredPosition = edge;
                _arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                _label.anchoredPosition = edge - direction.normalized * LabelGap;
                Show(true, false);
            }

            // The HUD stays readable: a marker that would cover a panel moves off it, or waits while it cannot.
            if (!_keepOut.PlaceTogether(inView ? _ring : _arrow, _label))
            {
                Show(false, false);
            }
        }

        private void Show(bool arrow, bool ring)
        {
            SetActive(_arrow, arrow);
            SetActive(_ring, ring);
            SetActive(_label, arrow || ring);
        }

        private static void SetActive(RectTransform rect, bool on)
        {
            if (rect.gameObject.activeSelf != on)
            {
                rect.gameObject.SetActive(on);
            }
        }
    }
}
