using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Levels
{
    /// <summary>
    /// Pieces of decoration on their way into the ground (round PT2): each one a boss has pressed down is drawn on its own
    /// for a moment, tipping a little and sinking by its whole height, and then no more. Part of the
    /// <see cref="EnvironmentInstancer"/>, which draws the pieces that stand.
    /// </summary>
    public sealed class SinkingPieces
    {
        private const float Seconds = 0.6f;
        private const float TipDegrees = 14f;

        private struct Piece
        {
            public Mesh Mesh;
            public Material Material;
            public Matrix4x4 Matrix;
            public Bounds Bounds;
            public float Age;
        }

        private readonly List<Piece> _pieces = new List<Piece>(16);

        /// <summary>How many are sinking right now.</summary>
        public int Count => _pieces.Count;

        public void Add(Mesh mesh, Material material, Matrix4x4 matrix, Bounds bounds) =>
            _pieces.Add(new Piece { Mesh = mesh, Material = material, Matrix = matrix, Bounds = bounds });

        public void Draw(float deltaTime, int layer)
        {
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                Piece piece = _pieces[i];
                piece.Age += deltaTime;
                if (piece.Age >= Seconds)
                {
                    _pieces.RemoveAt(i);
                    continue;
                }

                _pieces[i] = piece;
                // Slow at first and then gone: the weight comes down on it.
                float share = piece.Age / Seconds;
                share *= share;
                var foot = new Vector3(piece.Bounds.center.x, piece.Bounds.min.y, piece.Bounds.center.z);
                Matrix4x4 down = Matrix4x4.Translate(foot + Vector3.down * (piece.Bounds.size.y * share))
                    * Matrix4x4.Rotate(Quaternion.Euler(TipDegrees * share, 0f, TipDegrees * share)) * Matrix4x4.Translate(-foot);
                var parameters = new RenderParams(piece.Material)
                {
                    layer = layer,
                    shadowCastingMode = ShadowCastingMode.On,
                    receiveShadows = true,
                    worldBounds = piece.Bounds,
                };
                Graphics.RenderMesh(parameters, piece.Mesh, 0, down * piece.Matrix);
            }
        }
    }
}
