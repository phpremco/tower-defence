using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Combat
{
    /// <summary>
    /// The jagged arcs of a charge that runs from body to body, view only: the Arc Laser's jumps and Spencer's Arc Blade.
    /// Lines are built as a longer chain asks for them and reused; they hang beside whoever threw them, so an arc outlives
    /// a shot that goes back to its pool.
    /// </summary>
    public sealed class ArcChain
    {
        private const int ArcPoints = 7;
        private const float ArcJitter = 0.2f;

        private static readonly Color ArcColor = new Color(0.72f, 0.86f, 1f);

        private readonly List<LineRenderer> _arcs = new List<LineRenderer>();
        private readonly List<BeamFade> _fades = new List<BeamFade>();
        private readonly Transform _parent;
        private readonly float _width;
        private readonly float _seconds;
        private readonly Vector3 _lift;

        /// <param name="lift">How far above the given places the arcs run, so they cross the bodies and not the ground between their feet.</param>
        public ArcChain(Transform parent, float width, float seconds, float lift)
        {
            _parent = parent;
            _width = width;
            _seconds = seconds;
            _lift = Vector3.up * lift;
        }

        /// <summary>Throws the arcs along these places, in the thrower's colour leaned towards the charge's own pale blue.</summary>
        public void Show(IReadOnlyList<Vector3> points, Color color)
        {
            for (int jump = 0; jump + 1 < points.Count; jump++)
            {
                if (jump == _arcs.Count)
                {
                    AddArc();
                }

                Lay(_arcs[jump], points[jump] + _lift, points[jump + 1] + _lift);
                _arcs[jump].startColor = _arcs[jump].endColor = Color.Lerp(color, ArcColor, 0.5f);
                _fades[jump].Show(_width);
                _fades[jump].Begin(_seconds);
            }
        }

        // A jagged line: the middle points stray to both sides and up, the ends stay on the two bodies.
        private static void Lay(LineRenderer arc, Vector3 from, Vector3 to)
        {
            Vector3 side = Vector3.Cross((to - from).normalized, Vector3.up);
            LineKit.FitEnds(arc, Vector3.Distance(from, to));
            for (int i = 0; i < ArcPoints; i++)
            {
                float t = i / (float)(ArcPoints - 1);
                float stray = Mathf.Sin(t * Mathf.PI) * ArcJitter;
                arc.SetPosition(i, Vector3.Lerp(from, to, t) + side * Random.Range(-stray, stray) + Vector3.up * Random.Range(0f, stray));
            }
        }

        private void AddArc()
        {
            var go = new GameObject("JumpArc");
            go.transform.SetParent(_parent, false);
            var line = go.AddComponent<LineRenderer>();
            BeamFade fade = go.AddComponent<BeamFade>();
            line.useWorldSpace = true;
            line.positionCount = ArcPoints;
            line.shadowCastingMode = ShadowCastingMode.Off;
            LineKit.UseBeam(line);
            line.enabled = false;
            _arcs.Add(line);
            _fades.Add(fade);
        }
    }
}
