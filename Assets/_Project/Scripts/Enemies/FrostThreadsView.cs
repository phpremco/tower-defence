using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// Who heals whom, view only: a slack green thread from the weaver's spindle to every creature it mends
    /// (<see cref="FrostThreads.Tied"/>), with beads of light running along it to the mended body, a green pool under that
    /// body, and a faint ring on the ground as wide as the threads reach. The green is kept for healing on this continent.
    /// </summary>
    [RequireComponent(typeof(FrostThreads))]
    public sealed class FrostThreadsView : MonoBehaviour
    {
        private const int Points = 12;
        private const float ThreadWidth = 0.2f;
        private const float Sag = 0.3f;
        private const float SwayCells = 0.12f;
        private const float SwayPerSecond = 2.3f;
        private const float SpindleHeight = 0.95f;
        private const float BodyHeight = 0.3f;
        private const float BeadsPerSecond = 1.6f;
        private const float BeadHalf = 0.14f;
        private const float RestAlpha = 0.6f;
        private const float PoolRadius = 0.6f;
        private const float PoolGlow = 0.75f;
        private const float RingShare = 0.94f;
        private const float RestRing = 0.16f;
        private const float WeaveRing = 0.5f;

        /// <summary>Spring green: only the weavers' healing wears it.</summary>
        private static readonly Color ThreadGreen = new Color(0.42f, 1f, 0.5f);

        // Deeper than the pools: a line's colour is clamped at one and added to pale snow, where spring green turns white.
        private static readonly Color StrandGreen = new Color(0.06f, 0.95f, 0.22f);

        private sealed class Thread
        {
            public LineRenderer Line;
            public Transform Pool;
            public readonly Gradient Gradient = new Gradient();
        }

        private readonly List<Thread> _threads = new List<Thread>();
        private readonly GradientColorKey[] _colours = { new GradientColorKey(StrandGreen, 0f), new GradientColorKey(StrandGreen, 1f) };
        private readonly GradientAlphaKey[] _alphas = new GradientAlphaKey[5];
        private FrostThreads _weaver;
        private Enemy _enemy;
        private EnemyView _view;
        private Transform _holder;
        private Material _ringMaterial;
        private float _clock;
        private float _weaveLeft;

        private void Awake()
        {
            _weaver = GetComponent<FrostThreads>();
            _enemy = GetComponent<Enemy>();
            _view = GetComponent<EnemyView>();
            _weaver.Wove += OnWove;
        }

        private void OnDestroy()
        {
            _weaver.Wove -= OnWove;
            if (_ringMaterial != null)
            {
                Destroy(_ringMaterial);
            }

            if (_holder != null)
            {
                Destroy(_holder.gameObject);
            }
        }

        private void OnDisable()
        {
            if (_holder != null)
            {
                _holder.gameObject.SetActive(false);
            }
        }

        // A boss weaves under its own powers' clips; the small weaver spins as it starts.
        private void OnWove()
        {
            if (_view != null && !_enemy.Definition.IsBoss)
            {
                ModelClip clip = _view.ClipOf(ModelClipRole.Power);
                if (clip != null)
                {
                    _view.PlayScripted(ModelClipRole.Power);
                    _weaveLeft = clip.Length;
                }
            }
        }

        private void TickWeave()
        {
            if (_weaveLeft > 0f)
            {
                _weaveLeft -= Time.deltaTime;
                if (_weaveLeft <= 0f)
                {
                    _view.ReleaseScript();
                }
            }
        }

        private void LateUpdate()
        {
            TickWeave();
            if (!_enemy.IsAlive || _enemy.IsConcealed || !_weaver.Spec.Mends)
            {
                OnDisable();
                return;
            }

            if (_holder == null)
            {
                Build();
            }

            _holder.gameObject.SetActive(true);
            _clock += Time.deltaTime;
            IReadOnlyList<Enemy> tied = _weaver.Tied;
            while (_threads.Count < tied.Count)
            {
                _threads.Add(AddThread());
            }

            Vector3 from = _enemy.Position + Vector3.up * (SpindleHeight * _enemy.Definition.Scale);
            for (int i = 0; i < _threads.Count; i++)
            {
                bool used = i < tied.Count;
                _threads[i].Line.enabled = used;
                _threads[i].Pool.gameObject.SetActive(used);
                if (used)
                {
                    Lay(_threads[i], from, tied[i].Position, i);
                }
            }

            _holder.position = _enemy.Position;
            GlowDecal.SetColour(_ringMaterial, ThreadGreen * (tied.Count > 0 ? WeaveRing : RestRing));
        }

        // Slack and a little alive: it hangs through between the two bodies and sways, each thread in its own time.
        private void Lay(Thread thread, Vector3 from, Vector3 body, int index)
        {
            Vector3 to = body + Vector3.up * BodyHeight;
            Vector3 side = Vector3.Cross(to - from, Vector3.up).normalized;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                float belly = Mathf.Sin(t * Mathf.PI);
                float sway = Mathf.Sin(_clock * SwayPerSecond + index * 1.7f + t * 4f) * SwayCells * belly;
                thread.Line.SetPosition(i, Vector3.Lerp(from, to, t) + side * sway + Vector3.down * (Sag * belly));
            }

            // One bead of light that leaves the weaver and arrives at the body: it shows which way the healing runs.
            float bead = Mathf.Lerp(BeadHalf, 1f - BeadHalf, Mathf.Repeat(_clock * BeadsPerSecond + index * 0.37f, 1f));
            _alphas[0] = new GradientAlphaKey(RestAlpha, 0f);
            _alphas[1] = new GradientAlphaKey(RestAlpha, bead - BeadHalf);
            _alphas[2] = new GradientAlphaKey(1f, bead);
            _alphas[3] = new GradientAlphaKey(RestAlpha, bead + BeadHalf);
            _alphas[4] = new GradientAlphaKey(RestAlpha, 1f);
            thread.Gradient.SetKeys(_colours, _alphas);
            thread.Line.colorGradient = thread.Gradient;
            thread.Pool.position = body;
        }

        private void Build()
        {
            _holder = new GameObject("FrostThreads").transform;
            _holder.SetParent(transform.parent, false);
            float reach = _weaver.Spec.Radius;
            GameObject ring = GlowDecal.PlaceRing(_holder, ThreadGreen * RestRing, reach * RingShare, reach);
            _ringMaterial = ring.GetComponent<Renderer>().material;
        }

        private Thread AddThread()
        {
            var go = new GameObject("Thread");
            go.transform.SetParent(_holder, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.widthMultiplier = ThreadWidth;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            LineKit.UseBeam(line);
            var pool = new GameObject("Mended").transform;
            pool.SetParent(_holder, false);
            GlowDecal.PlacePool(pool, ThreadGreen * PoolGlow, PoolRadius);
            return new Thread { Line = line, Pool = pool };
        }
    }
}
