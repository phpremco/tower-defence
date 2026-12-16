using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Hero
{
    /// <summary>Arc Blade, view only: the charge of a cut (<see cref="Commander.Arced"/>) drawn from body to body.</summary>
    public sealed class ArcBladeView : MonoBehaviour
    {
        // Wider and longer than the Arc Laser's: he cuts about once a second, so each chain has to be seen by itself.
        private const float ArcWidth = 0.26f;
        private const float ArcSeconds = 0.32f;

        // The hero reports the ground a body stands on: the arc has to clear the back of a big one.
        private const float ArcHeight = 0.75f;

        private Commander _hero;
        private Color _colour;
        private ArcChain _arcs;

        public static ArcBladeView Create(Transform parent, Commander hero, Color bladeColour)
        {
            var go = new GameObject("ArcBlade");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<ArcBladeView>();
            view._hero = hero;
            view._colour = bladeColour;
            view._arcs = new ArcChain(go.transform, ArcWidth, ArcSeconds, ArcHeight);
            hero.Arced += view.OnArced;
            return view;
        }

        private void OnDestroy()
        {
            if (_hero != null)
            {
                _hero.Arced -= OnArced;
            }
        }

        private void OnArced(IReadOnlyList<Vector3> points) => _arcs.Show(points, _colour);
    }
}
