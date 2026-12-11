using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The hidden trait (C2): a creature that goes out of every gun's aim for a set time and says so first. It runs the
    /// creature's <see cref="HiddenWindowSpec"/> on a <see cref="HiddenWindowClock"/> and hides it through the
    /// concealment the bosses already use (<see cref="Enemy.SetConcealed"/>): no tower, drone or hero aims at it, an aimed
    /// shot already on its way misses, and a blast that lands on the spot reaches it at the spec's share. It stays in
    /// the open while it stands at a gate or the base, strikes a gun or is moved by a boss, and a hidden creature that
    /// reaches a gate comes up there. Knows nothing of how it looks: <see cref="HiddenWindowView"/> listens.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class HiddenWindow : MonoBehaviour
    {
        // Spreads the individuals of a pack over the stagger from the pace each already has (EnemySpawner draws it from
        // the level's seeded stream), so no second random draw is needed and a seeded game stays the same game.
        private const float PaceSpread = 37f;

        private readonly HiddenWindowClock _clock = new HiddenWindowClock();
        private Enemy _enemy;
        private HiddenWindowSpec _spec;

        public HiddenPhase Phase => _clock.Phase;

        /// <summary>True while no gun can aim at it.</summary>
        public bool IsHidden => _clock.Phase == HiddenPhase.Hidden;

        /// <summary>Raised when the telegraph starts, with the seconds until it is gone.</summary>
        public event Action<float> Warned;

        /// <summary>Raised when it is gone from every aim, with the seconds it stays so.</summary>
        public event Action<float> Hid;

        /// <summary>Raised when it is a target again; true when something held it up (a gate, a decoy) and it came up for that.</summary>
        public event Action<bool> Surfaced;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _enemy.Initialized += OnInitialized;
            _enemy.Deactivated += OnDeactivated;
            _enemy.Stepped += Step;
        }

        private void OnDestroy()
        {
            if (_enemy != null)
            {
                _enemy.Initialized -= OnInitialized;
                _enemy.Deactivated -= OnDeactivated;
                _enemy.Stepped -= Step;
            }
        }

        private void OnInitialized(Enemy enemy)
        {
            _spec = enemy.Definition.Hidden;
            float shift = enemy.SpeedMultiplier * PaceSpread;
            _clock.Reset(_spec, shift - Mathf.Floor(shift));
        }

        // The creature itself drops its concealment when it leaves the field; the clock only has to stop.
        private void OnDeactivated(Enemy enemy) => _clock.Surface();

        /// <summary>
        /// Advances the window by a time step. The creature's own step raises it (<see cref="Enemy.Stepped"/>), so a probe
        /// that steps creatures by hand steps their windows too (C2-F3); tests may call it directly.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (_enemy == null || !_enemy.IsAlive || !_spec.Hides)
            {
                return;
            }

            HiddenPhase before = _clock.Phase;
            // A lure holds it as a gate does, from the moment it turns to it (C2-F4): the Decoy Beacon brings diggers up.
            bool held = _enemy.IsBesieging || _enemy.IsStriking || _enemy.IsDirected || _enemy.IsLured;
            if (_clock.Tick(deltaTime, held))
            {
                Announce(before, held);
            }
        }

        /// <summary>Forces a hidden or diving creature up at once (the Decoy Beacon, C2-F4). Returns true when it was not in the open.</summary>
        public bool ForceUp()
        {
            HiddenPhase before = _clock.Phase;
            if (!_clock.Surface())
            {
                return false;
            }

            Announce(before, true);
            return true;
        }

        private void Announce(HiddenPhase before, bool forced)
        {
            switch (_clock.Phase)
            {
                case HiddenPhase.Warning:
                    Warned?.Invoke(_clock.PhaseLeft);
                    break;
                case HiddenPhase.Hidden:
                    _enemy.SetConcealed(true, _spec.BlastShare);
                    Hid?.Invoke(_clock.PhaseLeft);
                    break;
                default:
                    if (before == HiddenPhase.Hidden)
                    {
                        _enemy.SetConcealed(false);
                    }

                    Surfaced?.Invoke(forced);
                    break;
            }
        }
    }
}
