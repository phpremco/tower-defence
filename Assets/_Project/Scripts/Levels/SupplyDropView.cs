using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// What a supply pod looks like (S5, <see cref="LevelEventKind.SupplyDrop"/>), view only: a ring of the colony's
    /// colour on the marked cell and a pod that comes down on it over the mark's seconds, rests a while and is gone.
    /// PLACEHOLDER shapes from <see cref="PlaceholderVisuals"/>, written outside Unity (needs Unity verification); the
    /// pod's model, its chute and its sound replace them without touching the schedule. A pod is built on its first
    /// mark and reused after; a second pod marked while the first is still on the field gets a pod of its own.
    /// </summary>
    public sealed class SupplyDropView : MonoBehaviour
    {
        private const float DropHeight = 18f;
        private const float PodScale = 0.7f;
        // The drop pod of the level's environment set (S5 M2): closed while it falls, open on the ground with its
        // cargo on the deck. A set without the two pieces keeps the placeholder.
        private const string ClosedName = "SupplyPod_Closed";
        private const string OpenName = "SupplyPod_Open";
        private const float PodGlow = 0.6f;
        private const float RingRadius = 0.9f;
        private const float RestSeconds = 6f;

        // One pod with its mark on the ground.
        private sealed class Pod
        {
            public Transform Body;
            public GameObject Closed;
            public GameObject Open;
            public Transform Ring;
            public Vector2Int Cell;
            public Vector3 At;
            public float Fuse;
            public float Since;
            public bool Falling;
            public bool Resting;

            public bool Busy => Falling || Resting;
        }

        private readonly List<Pod> _pods = new List<Pod>(2);
        private LevelContext _context;
        private LevelEventSchedule _schedule;

        public void Initialize(LevelContext context)
        {
            _context = context;
            _schedule = context.Events;
            _schedule.Marked += OnMarked;
            _schedule.Landed += OnLanded;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_schedule != null)
            {
                _schedule.Marked -= OnMarked;
                _schedule.Landed -= OnLanded;
            }
        }

        private void OnMarked(LevelEvent levelEvent, Vector2Int cell, float seconds)
        {
            if (levelEvent.Kind != LevelEventKind.SupplyDrop)
            {
                return;
            }

            Pod pod = FreePod();
            pod.Cell = cell;
            pod.At = _context.Level.Grid.CellToWorld(cell);
            pod.Fuse = Mathf.Max(0.01f, seconds);
            pod.Since = 0f;
            pod.Falling = true;
            pod.Resting = false;
            pod.Ring.position = pod.At;
            pod.Ring.gameObject.SetActive(true);
            pod.Body.position = pod.At + Vector3.up * DropHeight;
            pod.Body.gameObject.SetActive(true);
            ShowOpen(pod, false);
            enabled = true;
        }

        // The pod that falls on the cell has landed. A level that is won lands a pod the moment it ends, even one
        // that was not marked yet (LevelEventSchedule.End): that one is paid out and never shown.
        private void OnLanded(LevelEvent levelEvent, Vector2Int cell)
        {
            if (levelEvent.Kind != LevelEventKind.SupplyDrop)
            {
                return;
            }

            for (int i = 0; i < _pods.Count; i++)
            {
                Pod pod = _pods[i];
                if (pod.Falling && pod.Cell == cell)
                {
                    pod.Falling = false;
                    pod.Resting = true;
                    pod.Since = 0f;
                    pod.Body.position = pod.At;
                    pod.Ring.gameObject.SetActive(false);
                    ShowOpen(pod, true);
                    return;
                }
            }
        }

        private void Update()
        {
            bool busy = false;
            bool over = _context.Outcome != LevelOutcome.Running;
            for (int i = 0; i < _pods.Count; i++)
            {
                Pod pod = _pods[i];
                pod.Since += Time.deltaTime;
                if (pod.Falling && over)
                {
                    // A lost level drops what was on the schedule's clock: no Landed comes, the pod must not hang there.
                    Hide(pod);
                }
                else if (pod.Falling)
                {
                    // Eases in: slow under the chute at the end.
                    float t = Mathf.Clamp01(pod.Since / pod.Fuse);
                    pod.Body.position = pod.At + Vector3.up * (DropHeight * (1f - t) * (1f - t));
                }
                else if (pod.Resting && pod.Since >= RestSeconds)
                {
                    Hide(pod);
                }

                busy |= pod.Busy;
            }

            enabled = busy;
        }

        // One piece of the set under the pod's holder, in the piece's own frame.
        private static GameObject Piece(Transform parent, EnvironmentMesh mesh)
        {
            var go = new GameObject(mesh.Name);
            go.transform.SetParent(parent, false);
            Matrix4x4 node = mesh.Node;
            go.transform.localPosition = node.GetColumn(3);
            go.transform.localRotation = node.rotation;
            go.transform.localScale = node.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh.Mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mesh.MaterialFor(ModelQuality.IsLow);
            renderer.shadowCastingMode = mesh.CastShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private static void ShowOpen(Pod pod, bool open)
        {
            if (pod.Closed != null)
            {
                pod.Closed.SetActive(!open);
                pod.Open.SetActive(open);
            }
        }

        private static void Hide(Pod pod)
        {
            pod.Falling = false;
            pod.Resting = false;
            pod.Body.gameObject.SetActive(false);
            pod.Ring.gameObject.SetActive(false);
        }

        private Pod FreePod()
        {
            for (int i = 0; i < _pods.Count; i++)
            {
                if (!_pods[i].Busy)
                {
                    return _pods[i];
                }
            }

            // The colony's own colour: a pod is ours, never the creatures'.
            Color colour = _context.Level.Theme != null ? _context.Level.Theme.BaseColor : Color.cyan;
            var pod = new Pod();
            EnvironmentSet set = _context.Level.Theme != null ? _context.Level.Theme.Environment : null;
            EnvironmentMesh closed = set != null ? set.Landmark(ClosedName) : null;
            EnvironmentMesh open = set != null ? set.Landmark(OpenName) : null;
            GameObject body;
            if (closed != null && open != null)
            {
                body = new GameObject("SupplyPod");
                body.transform.SetParent(transform, false);
                pod.Closed = Piece(body.transform, closed);
                pod.Open = Piece(body.transform, open);
            }
            else
            {
                body = PlaceholderVisuals.CreatePrimitive(PrimitiveType.Capsule, colour, transform, Vector3.zero, Vector3.one * PodScale, PodGlow);
                body.name = "SupplyPod";
            }

            body.SetActive(false);
            pod.Body = body.transform;
            // A holder of its own: the pool keeps its height above the ground inside it.
            pod.Ring = new GameObject("SupplyMark").transform;
            pod.Ring.SetParent(transform, false);
            GlowDecal.PlacePool(pod.Ring, colour, RingRadius);
            pod.Ring.gameObject.SetActive(false);
            _pods.Add(pod);
            return pod;
        }
    }
}
