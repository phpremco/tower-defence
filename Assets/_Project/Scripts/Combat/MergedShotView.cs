using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Shows what a merged gun's shot does beside its damage (C3-F3): the arcs the Arc Laser throws from creature to
    /// creature, and the ice that bursts off a chilled body the Shatter breaks. Built on the first such shot, so every
    /// other weapon's projectile carries nothing but the two handlers.
    /// </summary>
    [RequireComponent(typeof(Projectile))]
    public sealed class MergedShotView : MonoBehaviour
    {
        private const float ArcWidth = 0.17f;

        // Longer than the Arc Laser's interval, so its arcs read as one living chain and not as a blink.
        private const float ArcSeconds = 0.18f;

        // The arcs and the ice run through the bodies' middle, not over the ground between their feet.
        private const float BodyHeight = 0.12f;

        private const int Shards = 18;
        private const int LowShards = 9;
        private const float ShardGravity = 1.1f;

        private static readonly Color IceColor = new Color(0.72f, 0.95f, 1f);

        private Projectile _projectile;
        private VfxQuality _quality = VfxQuality.High;
        private ParticleSystem _ice;
        private ArcChain _arcs;

        public void Configure(VfxQuality quality) => _quality = quality;

        private void Awake()
        {
            _projectile = GetComponent<Projectile>();
            _projectile.Jumped += OnJumped;
            _projectile.Broke += OnBroke;
        }

        private void OnDestroy()
        {
            if (_projectile != null)
            {
                _projectile.Jumped -= OnJumped;
                _projectile.Broke -= OnBroke;
            }
        }

        private void OnJumped(IReadOnlyList<Vector3> points, Color color)
        {
            // Beside the projectile and not on it: the arc outlives the shot that threw it.
            _arcs ??= new ArcChain(transform.parent, ArcWidth, ArcSeconds, BodyHeight);
            _arcs.Show(points, color);
        }

        private void OnBroke(Vector3 position, Color color)
        {
            if (_ice == null)
            {
                _ice = ParticleKit.Create(transform.parent, "BrokenIce", Vector3.zero, IceColor, 0.4f, 0.8f, 0.24f, 0.5f, 2.6f, 5f, ShardGravity, 2 * Shards, 0.3f);
                ParticleKit.UseCell(_ice, MarkerArt.ParticleCell.FrostMote);
            }

            // From the middle of the body: at its feet a big creature hides the burst.
            _ice.transform.position = position + Vector3.up * BodyHeight;
            _ice.Emit(_quality.Lights ? Shards : LowShards);
        }
    }
}
