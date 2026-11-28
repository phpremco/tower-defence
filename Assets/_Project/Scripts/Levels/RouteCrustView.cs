using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The crust over a road that is sealed and breaks open during the level (S5 M5, Ember Shelf), view only: the
    /// window's sealed piece laid tile by tile along its road while the road is closed, its cracks brighter with every
    /// wave the break comes nearer, and the opened piece in its place from the wave the road opens (a flash that cools).
    /// The pieces are landmarks of the level's environment set, named on the <see cref="RouteWindow"/>; a window that
    /// names none, or a set without the piece, gets nothing and keeps the glow of <see cref="RouteSealView"/> alone.
    /// </summary>
    public sealed class RouteCrustView : MonoBehaviour
    {
        // The pieces are modelled for a road two cells wide, two cells of road a tile, their long side along the road.
        private const int CellsPerTile = 2;
        private const float ModelledWidth = 2f;
        private const float TileOverlap = 1.03f;

        // The road's last cells are the junction it shares with the road it joins.
        private const int JunctionCells = 2;

        // Just over the road's own surface, so the two never fight for the same depth.
        private const float Lift = 0.02f;

        // The cracks' light as a factor on the piece's own emission: from the first wave to the last before the break,
        // at the break, and once the opened crust has cooled.
        private const float QuietGlow = 0.6f;
        private const float NearGlow = 4f;
        private const float BreakGlow = 7f;
        private const float CooledGlow = 1.2f;
        private const float CoolSeconds = 2.5f;
        private const float GlowPerSecond = 2f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Quaternion LongSideForward = Quaternion.Euler(0f, -90f, 0f);
        private static readonly Quaternion HalfTurn = Quaternion.Euler(0f, 180f, 0f);

        private readonly List<Crust> _crusts = new List<Crust>();
        private LevelContext _context;
        private RouteSchedule _routes;

        // One road's crust: its tiles, the two pieces and a material of its own for each, so the glow is one colour set.
        private sealed class Crust
        {
            public RouteWindow Window;
            public readonly List<MeshFilter> Tiles = new List<MeshFilter>();
            public readonly List<MeshRenderer> Renderers = new List<MeshRenderer>();
            public EnvironmentMesh Sealed;
            public EnvironmentMesh Opened;
            public Material SealedMaterial;
            public Material OpenedMaterial;
            public Color SealedEmission;
            public Color OpenedEmission;
            public bool Open;
            public float Glow;
            public float Target;
        }

        public void Initialize(LevelContext context)
        {
            _context = context;
            _routes = context.Routes;
            EnvironmentSet set = context.Level.Theme != null ? context.Level.Theme.Environment : null;
            if (_routes == null || !_routes.Any || set == null)
            {
                enabled = false;
                return;
            }

            for (int i = 0; i < _routes.Windows.Count; i++)
            {
                RouteWindow window = _routes.Windows[i];
                EnvironmentMesh sealedPiece = set.Landmark(window.SealedPiece);
                if (sealedPiece == null || window.PathIndex >= context.Level.Paths.Length)
                {
                    continue;
                }

                _crusts.Add(Build(window, sealedPiece, set.Landmark(window.OpenedPiece)));
            }

            if (_crusts.Count == 0)
            {
                enabled = false;
                return;
            }

            _routes.RouteChanged += OnRouteChanged;
            _routes.RouteNearing += OnRouteNearing;
        }

        private void OnDestroy()
        {
            if (_routes != null)
            {
                _routes.RouteChanged -= OnRouteChanged;
                _routes.RouteNearing -= OnRouteNearing;
            }

            foreach (Crust crust in _crusts)
            {
                Destroy(crust.SealedMaterial);
                Destroy(crust.OpenedMaterial);
            }
        }

        private Crust Build(RouteWindow window, EnvironmentMesh sealedPiece, EnvironmentMesh openedPiece)
        {
            bool low = ModelQuality.IsLow;
            var crust = new Crust { Window = window, Sealed = sealedPiece, Opened = openedPiece };
            crust.SealedMaterial = new Material(sealedPiece.MaterialFor(low));
            crust.SealedEmission = EmissionOf(crust.SealedMaterial);
            if (openedPiece != null)
            {
                crust.OpenedMaterial = new Material(openedPiece.MaterialFor(low));
                crust.OpenedEmission = EmissionOf(crust.OpenedMaterial);
            }

            LevelDefinition level = _context.Level;
            Transform holder = new GameObject($"RouteCrust_{window.PathIndex}").transform;
            holder.SetParent(transform, false);
            var cells = new List<Vector2Int>(LevelValidator.LandPathCells(level.Paths[window.PathIndex].Waypoints));
            float across = level.RoadWidth * level.CellSize / ModelledWidth;
            for (int i = 0; i + CellsPerTile <= cells.Count - JunctionCells; i += CellsPerTile)
            {
                Vector3 from = level.Road.CentreOf(cells[i]);
                Vector3 to = level.Road.CentreOf(cells[i + CellsPerTile - 1]);
                Vector3 along = to - from;
                along.y = 0f;
                if (along.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                Vector3 at = (from + to) * 0.5f;
                at.y = level.Terrain.HeightAt(cells[i]) + Lift;
                Quaternion facing = Quaternion.LookRotation(along.normalized) * LongSideForward;
                // Every other tile is turned round, so the same cracks do not repeat down the road.
                facing = (i / CellsPerTile) % 2 == 1 ? facing * HalfTurn : facing;
                AddTile(crust, holder, at, facing, new Vector3(level.CellSize * TileOverlap, level.CellSize, across));
            }

            crust.Open = _routes.IsOpen(window.PathIndex);
            crust.Target = Resting(crust);
            crust.Glow = crust.Target;
            Wear(crust);
            return crust;
        }

        private static void AddTile(Crust crust, Transform holder, Vector3 at, Quaternion facing, Vector3 scale)
        {
            Transform tile = new GameObject("Crust").transform;
            tile.SetParent(holder, false);
            tile.SetPositionAndRotation(at, facing);
            tile.localScale = scale;
            // The mesh keeps its FBX node's frame under the tile (EnvironmentMesh.Node).
            Transform body = new GameObject("Mesh").transform;
            body.SetParent(tile, false);
            crust.Tiles.Add(body.gameObject.AddComponent<MeshFilter>());
            MeshRenderer renderer = body.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            crust.Renderers.Add(renderer);
        }

        private void OnRouteChanged(RouteWindow window, bool open)
        {
            Crust crust = Find(window);
            if (crust == null)
            {
                return;
            }

            crust.Open = open;
            Wear(crust);
            // The break itself: the cracks flare and cool.
            crust.Glow = open ? BreakGlow : crust.Glow;
            crust.Target = Resting(crust);
            enabled = true;
        }

        private void OnRouteNearing(RouteWindow window, int wavesLeft)
        {
            Crust crust = Find(window);
            if (crust != null)
            {
                crust.Target = Resting(crust);
                enabled = true;
            }
        }

        private Crust Find(RouteWindow window)
        {
            for (int i = 0; i < _crusts.Count; i++)
            {
                if (_crusts[i].Window == window)
                {
                    return _crusts[i];
                }
            }

            return null;
        }

        private float Resting(Crust crust) =>
            crust.Open ? CooledGlow : Mathf.Lerp(QuietGlow, NearGlow, _routes.Nearness(crust.Window, _context.WaveNumber));

        // The tiles wear the piece of the road's state; an opened road without an opened piece shows the bare road.
        private static void Wear(Crust crust)
        {
            EnvironmentMesh piece = crust.Open ? crust.Opened : crust.Sealed;
            Material material = crust.Open ? crust.OpenedMaterial : crust.SealedMaterial;
            for (int i = 0; i < crust.Tiles.Count; i++)
            {
                crust.Renderers[i].enabled = piece != null;
                if (piece == null)
                {
                    continue;
                }

                Transform body = crust.Tiles[i].transform;
                Matrix4x4 node = piece.Node;
                body.localPosition = node.GetColumn(3);
                body.localRotation = node.rotation;
                body.localScale = node.lossyScale;
                crust.Tiles[i].sharedMesh = piece.Mesh;
                crust.Renderers[i].sharedMaterial = material;
            }

            Light(crust);
        }

        private void Update()
        {
            bool moving = false;
            for (int i = 0; i < _crusts.Count; i++)
            {
                Crust crust = _crusts[i];
                float rate = crust.Glow > crust.Target ? (BreakGlow - CooledGlow) / CoolSeconds : GlowPerSecond;
                crust.Glow = Mathf.MoveTowards(crust.Glow, crust.Target, rate * Time.deltaTime);
                Light(crust);
                moving |= !Mathf.Approximately(crust.Glow, crust.Target);
            }

            enabled = moving;
        }

        private static void Light(Crust crust)
        {
            Material material = crust.Open ? crust.OpenedMaterial : crust.SealedMaterial;
            if (material != null && material.HasProperty(EmissionColorId))
            {
                material.SetColor(EmissionColorId, (crust.Open ? crust.OpenedEmission : crust.SealedEmission) * crust.Glow);
            }
        }

        private static Color EmissionOf(Material material) =>
            material.HasProperty(EmissionColorId) ? material.GetColor(EmissionColorId) : Color.black;
    }
}
