using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Levels
{
    /// <summary>
    /// The pieces of a span that falls (S5 M7a), view only: deck slabs, parapet stones and rubble that drop out of the
    /// bridge from its middle outward, tumble into the hole and are gone, in a cloud of dust. On the game's clock, or on
    /// a focus moment's, whose particles run while the game is held. Made when the span falls (once a level) and freed after.
    /// </summary>
    public sealed class SpanCollapse : MonoBehaviour
    {
        /// <summary>From the first crack until the last piece is gone.</summary>
        public const float Seconds = 2.8f;

        private const int SlabsAlong = 5;
        private const int SlabsAcross = 2;
        private const int Rubble = 16;
        private const float SlabThickness = 0.26f;
        private const float Gravity = 7f;
        private const float Spread = 0.9f;
        private const float Spin = 130f;
        // The middle goes first, the ends this much later.
        private const float EndDelay = 0.7f;
        private const float GoneDepth = 7f;
        private const float RubbleSize = 1.5f;
        private const int DustAtStart = 26;
        private const int DustAtEnd = 34;
        private const float SecondDust = 0.9f;
        private static readonly Color Dust = new Color(0.62f, 0.54f, 0.56f, 0.5f);
        private static readonly Color Ember = new Color(1f, 0.6f, 0.25f);

        private struct Piece
        {
            public Transform Body;
            public Vector3 Speed;
            public Vector3 Axis;
            public float Turn;
            public float Delay;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly List<Material> _owned = new List<Material>();
        private Func<float> _clock;
        private ParticleSystem _dust;
        private float _age;
        private bool _secondDust;

        /// <param name="halfLength">Half the length of the hole along the bridge (local x).</param>
        /// <param name="halfRoad">Half the width of the road (local z).</param>
        /// <param name="unscaled">True in a focus moment: the dust runs while the game is held.</param>
        public static SpanCollapse Create(Transform parent, Vector3 centre, Quaternion facing, float halfLength, float halfRoad, Color stone, Func<float> clock, bool unscaled)
        {
            var view = new GameObject("SpanCollapse").AddComponent<SpanCollapse>();
            view.transform.SetParent(parent, false);
            view.transform.SetPositionAndRotation(centre, facing);
            view._clock = clock;
            using (RandomHold.Begin())
            {
                view.Build(halfLength, halfRoad, stone, unscaled);
            }

            return view;
        }

        private void Build(float halfLength, float halfRoad, Color stone, bool unscaled)
        {
            Material slab = SurfaceMaterials.Create(stone, 0f, 0.15f);
            // They fall into the hole, which is drawn after everything that stands.
            slab.renderQueue = ChasmView.InsideQueue;
            _owned.Add(slab);
            float length = 2f * halfLength / SlabsAlong;
            float width = 2f * halfRoad / SlabsAcross;
            for (int x = 0; x < SlabsAlong; x++)
            {
                for (int z = 0; z < SlabsAcross; z++)
                {
                    var size = new Vector3(length * Random.Range(0.8f, 0.95f), SlabThickness, width * Random.Range(0.8f, 0.95f));
                    GameObject body = PlaceholderVisuals.CreatePrimitive(PrimitiveType.Cube, stone, transform, Vector3.zero, size);
                    body.GetComponent<Renderer>().sharedMaterial = slab;
                    Add(body, new Vector3(-halfLength + length * (x + 0.5f), 0f, -halfRoad + width * (z + 0.5f)), halfLength);
                }
            }

            for (int i = 0; i < Rubble; i++)
            {
                GameObject body = DebrisChunks.Create(transform, i % 5 == 0, RubbleSize, stone, Ember, out Vector3 _);
                body.SetActive(true);
                var shown = body.GetComponent<Renderer>();
                var own = new Material(shown.sharedMaterial) { renderQueue = ChasmView.InsideQueue };
                _owned.Add(own);
                shown.sharedMaterial = own;
                Add(body, new Vector3(Random.Range(-halfLength, halfLength), 0.2f, Random.Range(-halfRoad, halfRoad) * 1.15f), halfLength);
            }

            _dust = ParticleKit.UseSmoke(ParticleKit.Create(transform, "Dust", Vector3.zero, Dust, 1f, 2.2f, 0.6f, 1.3f, 0.5f, 2f, -0.04f, 90, halfLength));
            ParticleSystem.MainModule main = _dust.main;
            main.useUnscaledTime = unscaled;
            _dust.Emit(DustAtStart);
        }

        private void Add(GameObject body, Vector3 at, float halfLength)
        {
            body.transform.SetParent(transform, false);
            body.transform.localPosition = at;
            body.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _pieces.Add(new Piece
            {
                Body = body.transform,
                Speed = new Vector3(Random.Range(-Spread, Spread), Random.Range(0f, 0.8f), Random.Range(-Spread, Spread)),
                Axis = Random.onUnitSphere,
                Turn = Random.Range(-Spin, Spin),
                Delay = Mathf.Abs(at.x) / halfLength * EndDelay + Random.Range(0f, 0.2f),
            });
        }

        private void Update()
        {
            float dt = _clock();
            _age += dt;
            if (!_secondDust && _age >= SecondDust)
            {
                _secondDust = true;
                _dust.Emit(DustAtEnd);
            }

            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                if (_age < piece.Delay || !piece.Body.gameObject.activeSelf)
                {
                    continue;
                }

                piece.Speed += Vector3.down * (Gravity * dt);
                piece.Body.localPosition += piece.Speed * dt;
                piece.Body.Rotate(piece.Axis, piece.Turn * dt, Space.Self);
                _pieces[i] = piece;
                if (piece.Body.localPosition.y < -GoneDepth)
                {
                    piece.Body.gameObject.SetActive(false);
                }
            }

            if (_age >= Seconds)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            foreach (Material material in _owned)
            {
                Destroy(material);
            }
        }
    }
}
