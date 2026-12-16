using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The weaver's skill (C3, <see cref="MendSpec"/>): it ties threads to the wounded creatures nearest to it and mends
    /// them while they hold, and itself from each. A creature hangs on one thread at a time, so weavers never add up on a
    /// body; a boss takes no thread. Runs on the creature's own clock (<see cref="Enemy.Stepped"/>). Knows nothing of how it
    /// looks: <see cref="FrostThreadsView"/> reads <see cref="Tied"/>.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class FrostThreads : MonoBehaviour
    {
        // How often it looks round for wounded creatures, and how much further than its reach a tied one may drift before
        // the thread tears: without it a thread at the edge would flicker.
        private const float LookSeconds = 0.25f;
        private const float SlackCells = 0.5f;

        private readonly List<Enemy> _tied = new List<Enemy>(8);
        private readonly List<ITargetable> _around = new List<ITargetable>(32);
        private Enemy _enemy;
        private MendSpec _spec;
        private float _untilLook;

        /// <summary>The creatures that hang on its threads now.</summary>
        public IReadOnlyList<Enemy> Tied => _tied;

        public MendSpec Spec => _spec;

        /// <summary>Raised when it starts to weave: the first thread after none.</summary>
        public event Action Wove;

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
            LetGo();
            _spec = enemy.Definition.Mend;
            _untilLook = 0f;
        }

        private void OnDeactivated(Enemy enemy) => LetGo();

        /// <summary>Mends for a time step; the creature's own step raises it.</summary>
        public void Step(float deltaTime)
        {
            if (_enemy == null || !_enemy.IsAlive || !_spec.Mends)
            {
                return;
            }

            float reach = _spec.Radius + SlackCells;
            for (int i = _tied.Count - 1; i >= 0; i--)
            {
                Enemy body = _tied[i];
                if (body.Mender != this || !body.CanBeMended(_spec.LifeShare) || (body.Position - _enemy.Position).sqrMagnitude > reach * reach)
                {
                    body.Untie(this);
                    _tied.RemoveAt(i);
                }
            }

            _untilLook -= deltaTime;
            if (_untilLook <= 0f)
            {
                _untilLook += LookSeconds;
                Look();
            }

            for (int i = 0; i < _tied.Count; i++)
            {
                _tied[i].Mend(_spec.SharePerSecond * deltaTime, _spec.LifeShare);
                _enemy.Mend(_spec.SelfSharePerThread * deltaTime, _spec.SelfLifeShare);
            }
        }

        // Ties free threads to the nearest wounded creatures that hang on none.
        private void Look()
        {
            if (_tied.Count >= _spec.Threads)
            {
                return;
            }

            bool idle = _tied.Count == 0;
            _enemy.FindAround(_spec.Radius, _around);
            while (_tied.Count < _spec.Threads)
            {
                Enemy nearest = null;
                float best = float.MaxValue;
                foreach (ITargetable other in _around)
                {
                    if (other is Enemy body && body != _enemy && body.Mender == null && body.CanBeMended(_spec.LifeShare))
                    {
                        float distance = (body.Position - _enemy.Position).sqrMagnitude;
                        if (distance < best)
                        {
                            best = distance;
                            nearest = body;
                        }
                    }
                }

                if (nearest == null)
                {
                    break;
                }

                nearest.TieTo(this);
                _tied.Add(nearest);
            }

            _around.Clear();
            if (idle && _tied.Count > 0)
            {
                Wove?.Invoke();
            }
        }

        private void LetGo()
        {
            foreach (Enemy body in _tied)
            {
                body.Untie(this);
            }

            _tied.Clear();
        }
    }
}
