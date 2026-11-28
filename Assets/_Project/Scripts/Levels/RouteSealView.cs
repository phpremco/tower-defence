using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// What a road that opens or closes during the level looks like (S5, <see cref="RouteSchedule"/>), view only: a
    /// glow of the window's colour over the road's entrance while the road is closed or about to change, growing with
    /// every wave the change comes nearer, gone once the road is open and stays so. PLACEHOLDER, written outside Unity
    /// (needs Unity verification): the crust with its cracks (level 17) and the span that falls (level 19) are models
    /// and clips still to be made; they listen to the same two events and replace this glow.
    /// </summary>
    public sealed class RouteSealView : MonoBehaviour
    {
        private const float ClosedRadius = 1.6f;
        private const float WarnRadius = 0.6f;
        private const float GrowSeconds = 1.5f;
        // The pool is made a cell wide and its holder is scaled to the radius asked for.
        private const float UnitRadius = 0.5f;

        private readonly List<RouteWindow> _windows = new List<RouteWindow>();
        private readonly List<Transform> _seals = new List<Transform>();
        private readonly List<float> _targets = new List<float>();
        private readonly List<float> _radii = new List<float>();
        private LevelContext _context;
        private RouteSchedule _routes;

        public void Initialize(LevelContext context)
        {
            _context = context;
            _routes = context.Routes;
            if (_routes == null || !_routes.Any)
            {
                enabled = false;
                return;
            }

            for (int i = 0; i < _routes.Windows.Count; i++)
            {
                RouteWindow window = _routes.Windows[i];
                if (window.PathIndex >= context.Level.Paths.Length)
                {
                    continue;
                }

                // A holder of its own, so the glow can be sized as a whole however the pool itself is built.
                Transform seal = new GameObject($"RouteSeal_{window.PathIndex}").transform;
                seal.SetParent(transform, false);
                seal.position = FrontSplit.EntranceOf(context.Level, window.PathIndex);
                GlowDecal.PlacePool(seal, window.Color, UnitRadius);
                _windows.Add(window);
                _seals.Add(seal);
                _radii.Add(0f);
                _targets.Add(Radius(window, 0));
                Apply(_seals.Count - 1, _targets[_targets.Count - 1]);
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
        }

        private void OnRouteChanged(RouteWindow window, bool open) => Retarget(window);

        private void OnRouteNearing(RouteWindow window, int wavesLeft) => Retarget(window);

        private void Retarget(RouteWindow window)
        {
            int index = _windows.IndexOf(window);
            if (index >= 0)
            {
                _targets[index] = Radius(window, _context.WaveNumber);
                enabled = true;
            }
        }

        // A closed road wears its seal whole and a little larger the nearer its opening comes; an open road that will
        // close wears a small warning that grows; an open road that stays open wears nothing.
        private float Radius(RouteWindow window, int waveNumber)
        {
            float near = _routes.Nearness(window, waveNumber);
            return _routes.IsOpen(window.PathIndex) ? near * WarnRadius * 2f : ClosedRadius * (1f + near * 0.5f);
        }

        private void Update()
        {
            bool moving = false;
            for (int i = 0; i < _seals.Count; i++)
            {
                float next = Mathf.MoveTowards(_radii[i], _targets[i], Time.deltaTime * ClosedRadius / GrowSeconds);
                Apply(i, next);
                moving |= !Mathf.Approximately(next, _targets[i]);
            }

            enabled = moving;
        }

        private void Apply(int index, float radius)
        {
            _radii[index] = radius;
            _seals[index].gameObject.SetActive(radius > 0.01f);
            _seals[index].localScale = Vector3.one * (radius / UnitRadius);
        }
    }
}
