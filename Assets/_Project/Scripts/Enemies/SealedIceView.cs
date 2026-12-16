using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The clear ice of a sealed creature (C3-F7), view only: cold glints over its back and a pale line over its health bar
    /// while the ice holds, a bright tick when a hit slides off, and a burst of shards when Thermal Shock breaks it. From
    /// then on it looks like the creature under the ice. Reads <see cref="Enemy.IsSealed"/> and never touches it.
    /// </summary>
    [RequireComponent(typeof(Enemy), typeof(EnemyView))]
    public sealed class SealedIceView : MonoBehaviour
    {
        private const float GlintsPerSecond = 7f;
        private const int GlintMax = 24;
        private const int TickGlints = 3;
        private const int BurstShards = 46;
        private const int BurstMax = 64;
        private const float BodyHeight = 0.6f;
        private const float BodyRadius = 0.5f;
        // A beam lands every frame: more ticks than this a second read as a steady glow.
        private const float TickSeconds = 0.12f;
        private static readonly Color Glint = new Color(0.85f, 0.97f, 1f);
        private static readonly Color Shard = new Color(0.7f, 0.93f, 1f);
        private static readonly Color SealedLine = new Color(0.85f, 0.97f, 1f);

        private readonly EnemyAttachments _attachments = new EnemyAttachments();
        private Enemy _enemy;
        private EnemyView _view;
        private ParticleSystem _glints;
        private ParticleSystem _shards;
        private float _sinceTick;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _view = GetComponent<EnemyView>();
            _enemy.Initialized += OnInitialized;
            _enemy.DamagedBy += OnDamaged;
            _enemy.SealBroke += OnBroke;
            _enemy.Deactivated += OnDeactivated;
        }

        private void OnDestroy()
        {
            _enemy.Initialized -= OnInitialized;
            _enemy.DamagedBy -= OnDamaged;
            _enemy.SealBroke -= OnBroke;
            _enemy.Deactivated -= OnDeactivated;
        }

        private void OnInitialized(Enemy enemy)
        {
            if (_glints == null && enemy.Definition.Seal.Seals)
            {
                Build(enemy.Definition.Scale);
            }

            Show(enemy.IsSealed);
        }

        private void Build(float scale)
        {
            float radius = BodyRadius * scale;
            _glints = _attachments.Track(ParticleKit.UseCell(
                ParticleKit.Create(transform.parent, "SealedGlints", Vector3.zero, Glint, 0.25f, 0.6f, 0.04f, 0.1f, 0f, 0.15f, 0f, GlintMax, radius), MarkerArt.ParticleCell.FrostMote));
            _shards = _attachments.Track(ParticleKit.UseCell(
                ParticleKit.Create(transform.parent, "SealedShards", Vector3.zero, Shard, 0.5f, 1.1f, 0.07f, 0.2f, 2f, 4.5f, 1.4f, BurstMax, radius), MarkerArt.ParticleCell.FrostMote));
            ParticleKit.SetRate(_shards, 0f);
        }

        private void Show(bool holds)
        {
            _view.ShowSealed(holds ? SealedLine : (Color?)null);
            if (_glints != null)
            {
                ParticleKit.SetRate(_glints, holds ? GlintsPerSecond : 0f);
            }
        }

        private void OnDamaged(Enemy enemy, object source, float dealt)
        {
            if (_glints == null || !enemy.IsSealed || _sinceTick < TickSeconds)
            {
                return;
            }

            _sinceTick = 0f;
            _glints.Emit(TickGlints);
        }

        private void OnBroke(Enemy enemy)
        {
            Show(false);
            if (_shards != null)
            {
                _shards.transform.position = BodyPoint();
                _shards.Emit(BurstShards);
            }
        }

        private void OnDeactivated(Enemy enemy) => _attachments.Clear();

        private void LateUpdate()
        {
            _sinceTick += Time.deltaTime;
            if (_glints != null)
            {
                _glints.transform.position = BodyPoint();
            }
        }

        private Vector3 BodyPoint() => _enemy.Position + Vector3.up * (BodyHeight * _enemy.Definition.Scale);
    }
}
