using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// View only (round 88p): a structure that takes a creature's blow is knocked a hand's width away from it and
    /// springs back. It moves what the structure shows (its children), never the structure's own transform, which
    /// the logic reads as its position. Added to a structure the first time it is struck and reused after.
    /// </summary>
    public sealed class StruckNudge : MonoBehaviour
    {
        private const float Distance = 0.09f;
        private const float OutSeconds = 0.04f;
        private const float BackSeconds = 0.16f;

        private readonly List<Transform> _moved = new List<Transform>();
        private Vector3 _direction;
        private Vector3 _applied;
        private float _age;

        /// <summary>Knocks <paramref name="structure"/> along <paramref name="direction"/> (flat), scaled by <paramref name="strength"/>.</summary>
        public static void Play(Component structure, Vector3 direction, float strength = 1f)
        {
            if (structure == null)
            {
                return;
            }

            if (!structure.TryGetComponent(out StruckNudge nudge))
            {
                nudge = structure.gameObject.AddComponent<StruckNudge>();
            }

            nudge.Begin(direction, strength);
        }

        private void Begin(Vector3 direction, float strength)
        {
            Restore();
            direction.y = 0f;
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized * (Distance * strength) : Vector3.zero;
            _age = 0f;
            _moved.Clear();
            for (int i = 0; i < transform.childCount; i++)
            {
                _moved.Add(transform.GetChild(i));
            }

            enabled = true;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float out01 = Mathf.Clamp01(_age / OutSeconds);
            float back = Mathf.Clamp01((_age - OutSeconds) / BackSeconds);
            Move(_direction * (out01 * (1f - back) * (1f - back)));
            if (back >= 1f)
            {
                Restore();
                enabled = false;
            }
        }

        private void OnDisable() => Restore();

        private void Move(Vector3 offset)
        {
            Vector3 step = offset - _applied;
            _applied = offset;
            for (int i = 0; i < _moved.Count; i++)
            {
                if (_moved[i] != null)
                {
                    _moved[i].position += step;
                }
            }
        }

        private void Restore()
        {
            Move(Vector3.zero);
            _moved.Clear();
        }
    }
}
