using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The spans of a level whose roads cross a ravine (S5 M6, Kestrel Drop), view only: each
    /// <see cref="RoadSpan"/> wears its standing piece; a span whose road is scheduled to close cracks while the
    /// closing is announced (<see cref="RouteSchedule.RouteNearing"/>) and falls on the wave the road closes, in dust
    /// and a kick of the camera, with the road over the gap blacked out so the hole reads from above. A level without
    /// spans, or a set without the pieces, gets nothing.
    /// </summary>
    public sealed class RouteSpanView : MonoBehaviour
    {
        // The pieces are modelled six units between the abutment backs, for a road two cells wide.
        private const float ModelledLength = 6f;
        private const float ModelledWidth = 2f;

        // The abutments stand a little into the banks.
        private const float BankCells = 0.3f;

        // The deck lies just over the road's own surface (S5 M6: under it, as the causeway's, nothing of the span showed
        // from above: its ribs hang in ground the field draws flat).
        private const float Rise = 0.06f;
        private const float GapLift = 0.04f;

        // S5 M6b: the ravine beside a span is a black void, a bank row on each side of the road (the banks are drawn as
        // ravine, but as dark ground with seams the deck did not read as a bridge over anything). Beside the deck, not
        // under it: the deck's top lies at the road's height, below any sheet laid over the ground.
        private const float ChasmLift = 0.03f;
        private const float ChasmBankCells = 1f;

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

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Quaternion LongSideForward = Quaternion.Euler(0f, -90f, 0f);
        private static readonly Color Dust = new Color(0.5f, 0.46f, 0.44f);
        private static readonly Color Gap = new Color(0.015f, 0.012f, 0.02f);

        private readonly List<Span> _spans = new List<Span>();
        private LevelContext _context;
        private RouteSchedule _routes;
        private Material _gapMaterial;

        private sealed class Span
        {
            public RoadSpan Data;
            public RouteWindow Window;
            public Transform Body;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public GameObject GapCover;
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
            }

            if (_gapMaterial != null)
            {
                Destroy(_gapMaterial);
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

            // The road's own surface still runs over a fallen span: a black sheet over it is the hole.
            span.GapCover = GameObject.CreatePrimitive(PrimitiveType.Quad);
            span.GapCover.name = "Gap";
            Destroy(span.GapCover.GetComponent<Collider>());
            span.GapCover.transform.SetParent(transform, false);
            span.GapCover.transform.SetPositionAndRotation(span.Centre + Vector3.up * GapLift, Quaternion.LookRotation(Vector3.down, along));
            span.GapCover.transform.localScale = new Vector3(level.RoadWidth * level.CellSize, gap, 1f);
            var cover = span.GapCover.GetComponent<MeshRenderer>();
            cover.sharedMaterial = GapMaterial();
            cover.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Chasm(span.Centre, along, gap, level, 1f);
            Chasm(span.Centre, along, gap, level, -1f);
            Transform warning = new GameObject("SpanWarning").transform;
            warning.SetParent(transform, false);
            warning.position = span.Centre;
            span.Warning = GlowDecal.PlacePool(warning, WarningColour, WarningRadiusCells * level.CellSize, WarningLift);

            bool open = _routes == null || _routes.IsOpen(data.PathIndex);
            // S5 M6b: not before the first wave. At wave 0 a road that is open from wave 1 reads as one wave from a
            // change (RouteWindow.NextChange), so the north span wore its cracking piece from the start.
            bool warned = open && span.Window != null && _context.WaveNumber > 0 && _routes.Nearness(span.Window, _context.WaveNumber) > 0f;
            Wear(span, set, open ? (warned ? data.Warned : data.Intact) : data.Fallen, open ? (warned ? WarnedGlow : IntactGlow) : FallenGlow);
            span.GapCover.SetActive(!open);
            span.Warning.SetActive(warned);
            return span;
        }

        // The void the span crosses on one side of the road (side +1 or -1 across it).
        private void Chasm(Vector3 centre, Vector3 along, float gap, LevelDefinition level, float side)
        {
            Vector3 across = Vector3.Cross(Vector3.up, along).normalized;
            float offset = (level.RoadWidth + ChasmBankCells) * 0.5f * level.CellSize;
            GameObject chasm = GameObject.CreatePrimitive(PrimitiveType.Quad);
            chasm.name = "Chasm";
            Destroy(chasm.GetComponent<Collider>());
            chasm.transform.SetParent(transform, false);
            chasm.transform.SetPositionAndRotation(centre + across * (side * offset) + Vector3.up * ChasmLift, Quaternion.LookRotation(Vector3.down, along));
            chasm.transform.localScale = new Vector3(ChasmBankCells * level.CellSize, gap, 1f);
            var renderer = chasm.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GapMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
                if (span.Window == window && _routes.IsOpen(window.PathIndex))
                {
                    Wear(span, _context.Level.Theme.Environment, span.Data.Warned, WarnedGlow);
                    span.Warning.SetActive(true);
                }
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

                Wear(span, _context.Level.Theme.Environment, open ? span.Data.Intact : span.Data.Fallen, open ? IntactGlow : FallenGlow);
                span.GapCover.SetActive(!open);
                span.Warning.SetActive(false);
                if (!open)
                {
                    DustAt(span.Centre);
                    _context.BossImpact.Raise(FallKick);
                }
            }
        }

        private void DustAt(Vector3 at)
        {
            ProjectilePool projectiles = _context.Projectiles;
            if (projectiles != null)
            {
                projectiles.PlayBurst(new Vector3(at.x, 0f, at.z), DustRadius, projectiles.Vfx.Death, Dust);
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
            span.Owned.Add(material);
            if (material.HasProperty(EmissionColorId))
            {
                material.SetColor(EmissionColorId, material.GetColor(EmissionColorId) * glow);
            }

            span.Renderer.sharedMaterial = material;
        }

        private Material GapMaterial()
        {
            if (_gapMaterial == null)
            {
                _gapMaterial = SurfaceMaterials.Create(Gap, 0f, 0f);
            }

            return _gapMaterial;
        }
    }
}
