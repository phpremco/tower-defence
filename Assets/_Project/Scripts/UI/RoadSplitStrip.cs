using System.Collections.Generic;
using Game.Core;
using Game.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The per-road rows at the end of the next-wave preview (round 88m), on a level whose roads have entrances of their
    /// own: one row a road with an arrow that points from the middle of the field to that road's entrance, a bar as long
    /// as the road's share of the wave's walkers by health (round 88n; by head count before) and their number. The row of the road the wave leans on wears the
    /// heavy colour. Round 88n: a row ends
    /// with a wing and the number of flyers on the flight route that crosses that road's gates, so a raid's row says
    /// which front it flies over; the rows are as tall as a line of readable text so they read at 720p, and the strip
    /// hangs under the creature chips instead of taking their room on the top bar. It draws <see cref="FrontSplit"/>
    /// as it is and takes no input.
    /// </summary>
    public sealed class RoadSplitStrip
    {
        /// <summary>The height of the strip: two rows, each as tall as a line of readable text.</summary>
        public const float Height = 84f;

        // A wave of the campaign comes down two roads; a third row still fits.
        private const int MaxRows = 3;
        private const float Inset = 6f;
        private const float Gap = 8f;
        private const float ArrowSize = 34f;
        private const float BarWidth = 66f;
        private const float BarHeight = 16f;
        private const float CountWidth = 62f;
        private const float WingSize = 30f;
        private const float FlyerCountWidth = 56f;
        private const float MinFill = 3f;
        private const int CountSize = 32;
        private const float BarLeft = Inset + ArrowSize + Gap;
        private const float CountLeft = BarLeft + BarWidth + Gap;
        private const float GroundWidth = CountLeft + CountWidth + Inset;
        private const float WingLeft = GroundWidth;
        private const float AirWidth = WingLeft + WingSize + FlyerCountWidth + Inset;
        private static readonly Color Heavy = new Color(1f, 0.9f, 0.42f);
        private static readonly Color Plain = new Color(0.62f, 0.78f, 0.98f);
        private static readonly Color Sky = new Color(0.55f, 0.95f, 0.95f);
        private static readonly Color Track = new Color(0.02f, 0.05f, 0.1f, 0.9f);
        private static readonly Color Fill = new Color(0.07f, 0.12f, 0.21f, 0.97f);

        private readonly List<int> _roads = new List<int>();
        private readonly List<int> _routes = new List<int>();
        private readonly List<RoadShare> _shares = new List<RoadShare>();
        private readonly LevelContext _context;
        private readonly RectTransform _root;
        private readonly Row[] _rows;

        private sealed class Row
        {
            public RectTransform Root;
            public RectTransform Arrow;
            public Image ArrowImage;
            public RectTransform Bar;
            public Image BarImage;
            public Text Count;
            public Image Wing;
            public Text Flyers;
        }

        /// <param name="camera">The field's camera, for the direction of the arrows; null points them by the grid.</param>
        public RoadSplitStrip(LevelContext context, RectTransform parent, Font font, Camera camera)
        {
            _context = context;
            FrontSplit.Roads(context.Level, _roads);
            SortTopFirst(camera);
            FrontSplit.RoutesOver(context.Level, _roads, _routes);
            _root = UiKit.CreatePanel(parent, "RoadSplit", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, Fill).rectTransform;
            _root.pivot = new Vector2(0f, 1f);
            _root.sizeDelta = new Vector2(GroundWidth, Height);
            int rows = Mathf.Min(MaxRows, _roads.Count);
            _rows = new Row[HasRoads ? rows : 0];
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i] = CreateRow(font, i, rows, Direction(camera, _roads[i]));
            }

            _root.gameObject.SetActive(false);
        }

        /// <summary>True on a level whose walkers come in at two entrances or more: only there the strip shows.</summary>
        public bool HasRoads => _roads.Count >= 2;

        /// <summary>The rows as shown, the upper road on the screen first; empty while the strip is hidden.</summary>
        public IReadOnlyList<RoadShare> Shares => _shares;

        /// <summary>True while the strip is on screen.</summary>
        public bool Visible => _root.gameObject.activeSelf;

        /// <summary>The width the strip takes at the end of the preview for the wave it shows: wider when a row counts flyers.</summary>
        public float Width { get; private set; } = GroundWidth;

        /// <summary>True while a row shows flyers on its flight route.</summary>
        public bool ShowsFlyers => Width > GroundWidth;

        /// <summary>Reads the wave's split; the strip shows for any wave on a level with roads of its own.</summary>
        /// <param name="approach">How the wave's boss comes: one that comes up away from the roads is in no row.</param>
        public void Show(WaveDefinition wave, BossApproach approach = default)
        {
            FrontSplit.Collect(HasRoads ? wave : null, _roads, _context.Difficulty, _shares, _routes, approach.IsOffRoad ? approach.Boss : null);
            bool visible = _shares.Count > 0;
            _root.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            float total = Mathf.Max(1f, FrontSplit.TotalWeight(_shares));
            int mostFlyers = 0;
            for (int i = 0; i < _rows.Length; i++)
            {
                mostFlyers = Mathf.Max(mostFlyers, _shares[i].Flyers);
            }

            Width = mostFlyers > 0 ? AirWidth : GroundWidth;
            _root.sizeDelta = new Vector2(Width, Height);
            for (int i = 0; i < _rows.Length; i++)
            {
                RoadShare share = _shares[i];
                Color colour = share.Heavy ? Heavy : Plain;
                Row row = _rows[i];
                row.Root.sizeDelta = new Vector2(Width, row.Root.sizeDelta.y);
                row.ArrowImage.color = colour;
                row.BarImage.color = colour;
                row.Bar.sizeDelta = new Vector2(Mathf.Max(MinFill, BarWidth * share.Weight / total), BarHeight);
                row.Count.text = Loc.Format("hud.preview_count", share.Count);
                row.Count.color = colour;

                // The route with the most flyers of a raid that leans wears the heavy colour, like its road.
                bool show = share.Flyers > 0;
                Color sky = wave.AirRaid && share.Heavy && share.Flyers == mostFlyers ? Heavy : Sky;
                row.Wing.gameObject.SetActive(show);
                row.Flyers.gameObject.SetActive(show);
                row.Wing.color = sky;
                row.Flyers.color = sky;
                row.Flyers.text = show ? Loc.Format("hud.preview_count", share.Flyers) : string.Empty;
            }
        }

        /// <summary>Puts the strip's top left corner at this place under the preview's top left corner (y down is negative).</summary>
        public void Place(float x, float y) => _root.anchoredPosition = new Vector2(x, y);

        // The road whose entrance is highest on the screen gets the top row, so the rows read like the field.
        private void SortTopFirst(Camera camera)
        {
            _roads.Sort((a, b) => ScreenHeight(camera, b).CompareTo(ScreenHeight(camera, a)));
        }

        private float ScreenHeight(Camera camera, int road)
        {
            Vector3 entrance = FrontSplit.EntranceOf(_context.Level, road);
            return camera != null ? camera.WorldToScreenPoint(entrance).y : entrance.z;
        }

        // From the middle of the field to the road's entrance, as the camera shows it.
        private Vector2 Direction(Camera camera, int road)
        {
            LevelDefinition level = _context.Level;
            return ScreenDirection(level, camera, FrontSplit.EntranceOf(level, road));
        }

        /// <summary>From the middle of the field to a point of it, as the camera shows it (by the grid without a camera).</summary>
        public static Vector2 ScreenDirection(LevelDefinition level, Camera camera, Vector3 point)
        {
            Vector3 middle = level.Grid.CellToWorld(new Vector2Int(level.GridSize.x / 2, level.GridSize.y / 2));
            Vector2 direction = camera != null
                ? (Vector2)(camera.WorldToScreenPoint(point) - camera.WorldToScreenPoint(middle))
                : new Vector2(point.x - middle.x, point.z - middle.z);
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.left;
        }

        private Row CreateRow(Font font, int index, int rows, Vector2 direction)
        {
            float rowHeight = (Height - Inset * 2f) / rows;
            var row = new Row();
            row.Root = new GameObject("Road", typeof(RectTransform)).GetComponent<RectTransform>();
            row.Root.SetParent(_root, false);
            row.Root.anchorMin = row.Root.anchorMax = new Vector2(0f, 1f);
            row.Root.pivot = new Vector2(0f, 1f);
            row.Root.sizeDelta = new Vector2(GroundWidth, rowHeight);
            row.Root.anchoredPosition = new Vector2(0f, -Inset - index * rowHeight);

            row.ArrowImage = CreateImage(row.Root, "Arrow", IconFactory.Get(IconType.Arrow));
            row.Arrow = row.ArrowImage.rectTransform;
            PlaceLeft(row.Arrow, Inset + ArrowSize * 0.5f, ArrowSize, ArrowSize, 0.5f);
            row.Arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

            Image track = CreateImage(row.Root, "Track", null);
            track.color = Track;
            PlaceLeft(track.rectTransform, BarLeft, BarWidth, BarHeight, 0f);
            row.BarImage = CreateImage(row.Root, "Bar", null);
            row.Bar = row.BarImage.rectTransform;
            PlaceLeft(row.Bar, BarLeft, MinFill, BarHeight, 0f);

            row.Count = CreateCount(row.Root, "Count", font, CountLeft, CountWidth, rowHeight);
            row.Wing = CreateImage(row.Root, "Wing", IconFactory.Get(IconType.Air));
            PlaceLeft(row.Wing.rectTransform, WingLeft, WingSize, WingSize, 0f);
            row.Flyers = CreateCount(row.Root, "Flyers", font, WingLeft + WingSize, FlyerCountWidth, rowHeight);
            return row;
        }

        private static Text CreateCount(RectTransform parent, string name, Font font, float left, float width, float height)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = Mathf.Max(CountSize, UiKit.ReadableSize);
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            PlaceLeft(text.rectTransform, left, width, height, 0f);
            return text;
        }

        // Against the left edge of its row, centred on the row's height.
        private static void PlaceLeft(RectTransform rect, float x, float width, float height, float pivotX)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(pivotX, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static Image CreateImage(RectTransform parent, string name, Sprite sprite)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}
