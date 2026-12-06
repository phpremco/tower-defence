using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The spans of a level whose roads cross a ravine (S5 M6, Kestrel Drop), view only: each
    /// <see cref="RoadSpan"/> wears its standing piece over a hole with a real depth (<see cref="ChasmView"/>), between
    /// lit pylons with cables and parapets (<see cref="SpanRigging"/>). A span whose road is scheduled to close cracks
    /// while the closing is announced (<see cref="RouteSchedule.RouteNearing"/>: a kick, dust and the screen's marker
    /// the first time) and falls into the hole on the wave the road closes (<see cref="SpanCollapse"/>), as a focus
    /// moment where its data asks for one. A level without spans, or a set without the pieces, gets nothing.
    /// </summary>
    public sealed class RouteSpanView : MonoBehaviour
    {
        // The pieces are modelled six units between the abutment backs, for a road two cells wide.
        private const float ModelledLength = 6f;
        private const float ModelledWidth = 2f;

        // The abutments stand a little into the banks.
        private const float BankCells = 0.3f;

        // The deck lies a hand over the road's own surface, clear of the opening of the hole under it.
        private const float Rise = 0.16f;

        // S5 M7a: the hole reaches this far beyond the road on each side (M6b had a flat black sheet of one cell, which
        // read as a dark patch of ground).
        public const float ChasmSideCells = 2.1f;
        // The rock of the hole and the stone of the bridge are the theme's rock, greyed: pure plum read as plastic.
        private const float RimLift = 1.5f;
        private const float StoneLift = 1.15f;
        private const float Greyed = 0.55f;
        private const float CrackKick = 0.45f;
        private const float CrackDustRadius = 1.8f;
        private const int CrackPuffs = 30;
        private const float LampGlow = 3f;
        private const float WarnedLampGlow = 3f;
        // In a focus moment the span holds for a breath after the camera has come, and the hole is looked at after.
        private const float HoldBefore = 0.35f;

        // S5 M6b: the three states told apart by their glow as well as their shape: a whole span shows its stone (its
        // crack glyph had read as a warning from wave 1), a groaning one burns amber, a fallen one cools.
        private const float IntactGlow = 0.25f;
        private const float WarnedGlow = 8f;
        private const float FallenGlow = 0.6f;

        // A groaning span also lies in a pool of amber light (its cracks alone hardly told it from a whole one).
        private const float WarningRadiusCells = 2f;
        private const float WarningLift = 0.12f;
        private static readonly Color WarningColour = new Color(1f, 0.55f, 0.15f) * 0.9f;
        private const float FallKick = 0.7f;
        private const float DustRadius = 2.6f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Quaternion LongSideForward = Quaternion.Euler(0f, -90f, 0f);
        private static readonly Color Dust = new Color(0.5f, 0.46f, 0.44f);
        private static readonly Color CrackDustColour = new Color(0.62f, 0.56f, 0.54f, 0.5f);
        private static readonly Color CableColour = new Color(0.16f, 0.15f, 0.2f);
        private static readonly Color LampColour = new Color(1f, 0.82f, 0.5f);
        private static readonly Color WarnedLampColour = new Color(1f, 0.1f, 0.03f);
        private static readonly Color DeadLampColour = new Color(0.12f, 0.1f, 0.1f);

        private readonly List<Span> _spans = new List<Span>();
        private LevelContext _context;
        private RouteSchedule _routes;
        private ParticleSystem _crackDust;
        private FocusMoment _fall;
        private Span _falling;
        private float _fallWait;

        private sealed class Span
        {
            public RoadSpan Data;
            public RouteWindow Window;
            public Transform Body;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public MeshFilter Rigging;
            public Material Lamps;
            public Quaternion Facing;
            public float HalfLength;
            public float HalfRoad;
            public bool Cracked;
            public bool Down;
            public GameObject Warning;
            public Vector3 Centre;
            public readonly List<Material> Owned = new List<Material>();
        }

        public void Initialize(LevelContext context)
        {
            _context = context;
            _routes = context.Routes;
            LevelDefinition level = context.Level;
            EnvironmentSet set = level.Theme != null ? level.Theme.Environment : null;
            enabled = false;
            if (set == null || level.Spans.Length == 0)
            {
                return;
            }

            foreach (RoadSpan data in level.Spans)
            {
                if (data.PathIndex < level.Paths.Length && set.Landmark(data.Intact) != null)
                {
                    _spans.Add(Build(data, set));
                }
            }

            if (_routes != null && _spans.Count > 0)
            {
                _routes.RouteChanged += OnRouteChanged;
                _routes.RouteNearing += OnRouteNearing;
            }
        }

        private void OnDestroy()
        {
            if (_routes != null)
            {
                _routes.RouteChanged -= OnRouteChanged;
                _routes.RouteNearing -= OnRouteNearing;
            }

            foreach (Span span in _spans)
            {
                foreach (Material material in span.Owned)
                {
                    Destroy(material);
                }

                Destroy(span.Rigging.sharedMesh);
            }
        }

        private Span Build(RoadSpan data, EnvironmentSet set)
        {
            LevelDefinition level = _context.Level;
            Vector3 from = level.Road.CentreOf(data.From);
            Vector3 to = level.Road.CentreOf(data.To);
            Vector3 along = to - from;
            along.y = 0f;
            float gap = along.magnitude + level.CellSize;
            along = along.sqrMagnitude > 0.0001f ? along.normalized : Vector3.right;
            var span = new Span { Data = data, Window = WindowOf(data.PathIndex), Centre = (from + to) * 0.5f };
            span.Centre.y = level.Terrain.HeightAt(data.From);

            Transform holder = new GameObject($"RouteSpan_{data.PathIndex}").transform;
            holder.SetParent(transform, false);
            holder.SetPositionAndRotation(span.Centre + Vector3.up * Rise, Quaternion.LookRotation(along) * LongSideForward);
            float across = level.RoadWidth * level.CellSize / ModelledWidth;
            holder.localScale = new Vector3((gap + 2f * BankCells * level.CellSize) / ModelledLength, 1f, across);
            span.Body = new GameObject("Mesh").transform;
            span.Body.SetParent(holder, false);
            span.Filter = span.Body.gameObject.AddComponent<MeshFilter>();
            span.Renderer = span.Body.gameObject.AddComponent<MeshRenderer>();

            // Local x along the bridge, as the chasm and the rigging are built.
            span.Facing = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up);
            span.HalfLength = gap * 0.5f;
            span.HalfRoad = level.RoadWidth * level.CellSize * 0.5f;
            VisualTheme theme = level.Theme;
            float width = 2f * (span.HalfRoad + ChasmSideCells * level.CellSize);
            ChasmView.Create(transform, span.Centre, along, gap, width, span.HalfRoad, Lifted(theme.RockColor, RimLift), theme.RiftColor);
            BuildRigging(span, Lifted(theme.RockColor, StoneLift));
            Transform warning = new GameObject("SpanWarning").transform;
            warning.SetParent(transform, false);
            warning.position = span.Centre;
            span.Warning = GlowDecal.PlacePool(warning, WarningColour, WarningRadiusCells * level.CellSize, WarningLift);

            bool open = _routes == null || _routes.IsOpen(data.PathIndex);
            // S5 M6b: not before the first wave. At wave 0 a road that is open from wave 1 reads as one wave from a
            // change (RouteWindow.NextChange), so the north span wore its cracking piece from the start.
            bool warned = open && span.Window != null && _context.WaveNumber > 0 && _routes.Nearness(span.Window, _context.WaveNumber) > 0f;
            span.Cracked = warned;
            Show(span, set, open ? (warned ? SpanRigging.State.Warned : SpanRigging.State.Whole) : SpanRigging.State.Fallen);
            return span;
        }

        private static Color Lifted(Color colour, float gain)
        {
            Color lifted = Color.Lerp(colour, Color.white * colour.grayscale, Greyed) * gain;
            lifted.a = 1f;
            return lifted;
        }

        private void BuildRigging(Span span, Color stone)
        {
            var rigging = new GameObject("SpanRigging");
            rigging.transform.SetParent(transform, false);
            rigging.transform.SetPositionAndRotation(span.Centre + Vector3.up * Rise, span.Facing);
            span.Rigging = rigging.AddComponent<MeshFilter>();
            Material masonry = SurfaceMaterials.Create(stone, 0f, 0.2f);
            Material cable = SurfaceMaterials.Create(CableColour, 0f, 0.45f);
            span.Lamps = SurfaceMaterials.Create(LampColour, LampGlow, 0.5f);
            // Snapped cables hang into the hole, which is drawn after everything that stands.
            cable.renderQueue = ChasmView.InsideQueue;
            span.Owned.Add(masonry);
            span.Owned.Add(cable);
            span.Owned.Add(span.Lamps);
            rigging.AddComponent<MeshRenderer>().sharedMaterials = new[] { masonry, cable, span.Lamps };
        }

        // Everything that tells the state: the deck's piece and its glow, the rigging, the lamps, the pool of light.
        private static void Show(Span span, EnvironmentSet set, SpanRigging.State state)
        {
            bool warned = state == SpanRigging.State.Warned;
            bool fallen = state == SpanRigging.State.Fallen;
            Wear(span, set, fallen ? span.Data.Fallen : warned ? span.Data.Warned : span.Data.Intact, fallen ? FallenGlow : warned ? WarnedGlow : IntactGlow);
            Mesh old = span.Rigging.sharedMesh;
            span.Rigging.sharedMesh = SpanRigging.Build(state, span.HalfLength, span.HalfRoad);
            if (old != null)
            {
                Destroy(old);
            }

            Color lamps = fallen ? DeadLampColour : warned ? WarnedLampColour : LampColour;
            span.Lamps.SetColor(BaseColorId, lamps);
            span.Lamps.SetColor(EmissionColorId, fallen ? Color.black : lamps * (warned ? WarnedLampGlow : LampGlow));
            span.Warning.SetActive(warned);
        }

        private RouteWindow WindowOf(int pathIndex)
        {
            for (int i = 0; _routes != null && i < _routes.Windows.Count; i++)
            {
                if (_routes.Windows[i].PathIndex == pathIndex)
                {
                    return _routes.Windows[i];
                }
            }

            return null;
        }

        private void OnRouteNearing(RouteWindow window, int wavesLeft)
        {
            foreach (Span span in _spans)
            {
                if (span.Window != window || span.Cracked || !_routes.IsOpen(window.PathIndex))
                {
                    continue;
                }

                // The first crack is seen and felt, and the screen points at it; the game goes on.
                span.Cracked = true;
                Show(span, _context.Level.Theme.Environment, SpanRigging.State.Warned);
                CrackDust(span.Centre);
                // The kick draws its direction, which a fight's kicks do at the same moment in every game; this one is new.
                using (RandomHold.Begin())
                {
                    _context.BossImpact.Raise(CrackKick);
                }

                _context.PlaceCalled.Raise(span.Centre);
            }
        }

        private void OnRouteChanged(RouteWindow window, bool open)
        {
            foreach (Span span in _spans)
            {
                if (span.Window != window)
                {
                    continue;
                }

                span.Cracked = false;
                if (open)
                {
                    Show(span, _context.Level.Theme.Environment, SpanRigging.State.Whole);
                }
                else if (span.Data.Focus && _context.Focus != null && _fall == null)
                {
                    // It stands until the camera is there; a skip before that leaves the hole without the fall.
                    Span falling = span;
                    _fall = new FocusMoment(span.Centre, HoldBefore + SpanCollapse.Seconds, () => BeginFall(falling), () => EndFall(falling));
                    _context.Focus.Show(_fall);
                }
                else
                {
                    Drop(span, false);
                    _context.PlaceCalled.Raise(span.Centre);
                }
            }
        }

        private void BeginFall(Span span)
        {
            _falling = span;
            _fallWait = HoldBefore;
            enabled = true;
        }

        private void EndFall(Span span)
        {
            // Skipped before it fell: it is down all the same.
            if (!span.Down)
            {
                Show(span, _context.Level.Theme.Environment, SpanRigging.State.Fallen);
                span.Down = true;
            }

            _falling = null;
            _fall = null;
            enabled = false;
        }

        // Only while a span waits for its fall in a focus moment.
        private void Update()
        {
            if (_falling == null)
            {
                enabled = false;
                return;
            }

            _fallWait -= _context.Focus.DeltaTime;
            if (_fallWait <= 0f)
            {
                Span span = _falling;
                _falling = null;
                Drop(span, true);
            }
        }

        // The deck gives way: its pieces fall, what is left hangs on the banks.
        private void Drop(Span span, bool inScene)
        {
            span.Down = true;
            Show(span, _context.Level.Theme.Environment, SpanRigging.State.Fallen);
            FocusDirector focus = _context.Focus;
            System.Func<float> clock = inScene ? () => focus.DeltaTime : () => Time.deltaTime;
            SpanCollapse.Create(transform, span.Centre + Vector3.up * Rise, span.Facing, span.HalfLength, span.HalfRoad, Lifted(_context.Level.Theme.RockColor, StoneLift), clock, inScene);
            _context.BossImpact.Raise(FallKick);
            if (!inScene)
            {
                DustAt(span.Centre, DustRadius);
            }
        }

        // A puff of its own: the pooled bursts draw on the game's random stream for as long as they last.
        private void CrackDust(Vector3 at)
        {
            if (_crackDust == null)
            {
                _crackDust = ParticleKit.UseSmoke(ParticleKit.Create(transform, "CrackDust", Vector3.zero, CrackDustColour, 0.8f, 1.7f, 0.4f, 0.9f, 0.4f, 1.6f, -0.03f, CrackPuffs, CrackDustRadius));
            }

            _crackDust.transform.position = at + Vector3.up * Rise;
            _crackDust.Emit(CrackPuffs);
        }

        private void DustAt(Vector3 at, float radius)
        {
            ProjectilePool projectiles = _context.Projectiles;
            if (projectiles != null)
            {
                projectiles.PlayBurst(new Vector3(at.x, 0f, at.z), radius, projectiles.Vfx.Death, Dust);
            }
        }

        // The span in the piece of its state; a state without a piece of its own keeps the piece it wears.
        private static void Wear(Span span, EnvironmentSet set, string pieceName, float glow)
        {
            EnvironmentMesh piece = set.Landmark(pieceName);
            if (piece == null)
            {
                return;
            }

            Matrix4x4 node = piece.Node;
            span.Body.localPosition = node.GetColumn(3);
            span.Body.localRotation = node.rotation;
            span.Body.localScale = node.lossyScale;
            span.Filter.sharedMesh = piece.Mesh;
            var material = new Material(piece.MaterialFor(ModelQuality.IsLow));
            // Its ribs hang in the hole, which is drawn after everything that stands.
            material.renderQueue = ChasmView.InsideQueue;
            span.Owned.Add(material);
            if (material.HasProperty(EmissionColorId))
            {
                material.SetColor(EmissionColorId, material.GetColor(EmissionColorId) * glow);
            }

            span.Renderer.sharedMaterial = material;
        }
    }
}
