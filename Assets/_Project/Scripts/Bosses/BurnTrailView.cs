using Game.Core;
using Game.Enemies;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The short burning trail a fire walker leaves (C2, the Slagstrider): view only, nothing it touches is hurt. It is
    /// the Cinder Matriarch's lava trail at a small scale (<see cref="LavaTrail"/> for the patches, <see cref="LavaTrailView"/>
    /// for the ribbon), one per pooled creature, laid while it walks in the open and broken off while a lava wader stands in lava,
    /// where its trail is the lava itself. The trail's length and width come from the creature's data.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class BurnTrailView : MonoBehaviour
    {
        private const float Spacing = 0.3f;
        private const int Patches = 20;
        private const float PoolRadius = 0.22f;

        private Enemy _enemy;
        private LavaTrail _trail;
        private LavaTrailView _view;
        private System.Func<Vector3, bool> _inLava;
        private bool _wades;

        /// <summary>Gives a creature its trail once; a pooled creature keeps it for its next life.</summary>
        /// <param name="effects">Where the ribbon lives: the field's effects root, never under the creature (it must not move with it).</param>
        /// <param name="inLava">True for a point that lies in lava: the creature wades there and lays nothing.</param>
        public static void Attach(Enemy enemy, Transform effects, System.Func<Vector3, bool> inLava)
        {
            EnemyDefinition definition = enemy.Definition;
            if (definition == null || definition.BurnTrailSeconds <= 0f || enemy.TryGetComponent(out BurnTrailView _))
            {
                return;
            }

            var view = enemy.gameObject.AddComponent<BurnTrailView>();
            view._enemy = enemy;
            view._inLava = inLava;
            view._wades = definition.WadesLava;
            view._trail = new LavaTrail(definition.BurnTrailSeconds, Spacing, Patches);
            view._view = LavaTrailView.Create(effects, view._trail, PoolRadius * definition.BurnTrailWidth, definition.BurnTrailWidth);
            view._view.ReachUnder(enemy.transform);
            enemy.Initialized += view.OnInitialized;
            enemy.Deactivated += view.OnDeactivated;
        }

        private void OnDestroy()
        {
            if (_enemy != null)
            {
                _enemy.Initialized -= OnInitialized;
                _enemy.Deactivated -= OnDeactivated;
            }

            if (_view != null)
            {
                Destroy(_view.gameObject);
            }
        }

        // A new life starts with no trail; the old one is not left burning where the last creature died.
        private void OnInitialized(Enemy enemy) => Wipe();

        // What it laid last cools where it lies (the trail's view goes on without the creature).
        private void OnDeactivated(Enemy enemy) => _trail.Lift();

        private void Wipe()
        {
            _trail.Clear();
            _view.Clear();
        }

        private void Update()
        {
            if (_enemy == null || !_enemy.IsAlive)
            {
                return;
            }

            Vector3 at = _enemy.Position;
            if (_enemy.IsConcealed || (_wades && _inLava != null && _inLava(at)))
            {
                _trail.Lift();
                return;
            }

            _trail.Walk(at);
        }
    }
}
