using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Levels
{
    /// <summary>
    /// The staged dressing of a level (round ART): every <see cref="EnvironmentSetPiece"/> of its environment variant that
    /// comes or goes during the level, as an object of its own, shown on the waves its data names (the Warden's shadow under
    /// the ice until his raid, the hole he breaks, its slush, then its new black skin). View only: it listens to the wave
    /// count and changes nothing else.
    /// </summary>
    public sealed class SetPieceStageView : MonoBehaviour
    {
        private readonly List<(EnvironmentSetPiece Piece, GameObject Shown)> _pieces = new List<(EnvironmentSetPiece, GameObject)>();
        private LevelContext _context;

        public void Initialize(LevelContext context)
        {
            _context = context;
            LevelDefinition level = context.Level;
            EnvironmentSet set = level.Theme != null ? level.Theme.Environment : null;
            if (set != null)
            {
                Build(level, set);
            }

            if (_pieces.Count == 0)
            {
                enabled = false;
                return;
            }

            context.WaveStarted.Subscribe(OnWaveStarted);
            Show(context.WaveNumber);
        }

        private void OnDestroy()
        {
            if (_pieces.Count > 0 && _context != null)
            {
                _context.WaveStarted.Unsubscribe(OnWaveStarted);
            }
        }

        private void OnWaveStarted() => Show(_context.WaveNumber);

        private void Show(int wave)
        {
            foreach ((EnvironmentSetPiece piece, GameObject shown) in _pieces)
            {
                bool show = piece.ShowsOn(wave);
                if (shown.activeSelf != show)
                {
                    shown.SetActive(show);
                }
            }
        }

        private void Build(LevelDefinition level, EnvironmentSet set)
        {
            TerrainField field = null;
            bool low = ModelQuality.IsLow;
            foreach (EnvironmentSetPiece piece in set.SetPieces)
            {
                EnvironmentMesh mesh = piece != null && piece.IsStaged ? set.Piece(piece.Mesh) : null;
                if (mesh == null)
                {
                    continue;
                }

                // The landscape's own height field, as the static dressing stands on; built once, and only for a staged piece.
                field ??= new TerrainField(level, new RoadShape(level));
                Vector3 flat = piece.FlatPosition(level);
                Matrix4x4 place = piece.Placement(level, field.HeightAt(flat.x, flat.z)) * mesh.Node;
                var shown = new GameObject($"SetPiece {mesh.Name}");
                shown.transform.SetPositionAndRotation(place.GetColumn(3), place.rotation);
                shown.transform.localScale = place.lossyScale;
                shown.transform.SetParent(transform, true);
                shown.AddComponent<MeshFilter>().sharedMesh = mesh.Mesh;
                var renderer = shown.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = mesh.MaterialFor(low);
                renderer.shadowCastingMode = mesh.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                _pieces.Add((piece, shown));
            }
        }
    }
}
