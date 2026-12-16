using System.Collections.Generic;
using UnityEngine;

namespace Game.Drones
{
    /// <summary>
    /// Who hangs where over the field (round PT2: several attack drones on one creature hovered on one spot, on top of each
    /// other). Shared by the drones of a level. An attack drone keeps a station on a ring round its prey and the stations
    /// push each other apart along it at a limited turn, so drones that arrive together fan out smoothly, whichever
    /// creatures they are after; harvest drones on one ore node each get a place of their own round it. Repair drones need
    /// none of it: the dispatcher gives one structure to one drone. Pure logic without a scene.
    /// </summary>
    public sealed class DroneAirspace
    {
        /// <summary>World units two drones at work keep between them.</summary>
        public const float Spacing = 1.6f;

        // How fast a station moves along its ring, in radians a second: slower than a drone flies at its usual ring.
        private const float TurnRate = 1.6f;
        // Apart by this share of the spacing already counts as a full push, so the last bit does not take forever.
        private const float FullPush = 0.35f;
        private const float NodeRing = 1.5f;
        private const float NodeStepDegrees = 137.5f;

        private struct Station
        {
            public object Drone;
            public Vector3 At;
        }

        private struct Place
        {
            public object Drone;
            public int Node;
            public int Slot;
        }

        private readonly List<Station> _stations = new List<Station>(4);
        private readonly List<Place> _places = new List<Place>(4);

        /// <summary>
        /// Moves an attack drone's station along its ring away from the stations near it and returns its new bearing
        /// (radians round the prey). The drone is known from its first call until <see cref="Leave"/>.
        /// </summary>
        public float Settle(object drone, Vector3 prey, float radius, float bearing, float deltaTime)
        {
            int own = IndexOf(drone);
            if (own < 0)
            {
                own = _stations.Count;
                _stations.Add(new Station { Drone = drone });
            }

            Vector3 at = On(prey, radius, bearing);
            float push = 0f;
            for (int i = 0; i < _stations.Count; i++)
            {
                if (i == own)
                {
                    continue;
                }

                float dx = at.x - _stations[i].At.x;
                float dz = at.z - _stations[i].At.z;
                float gap = Mathf.Sqrt(dx * dx + dz * dz);
                if (gap >= Spacing)
                {
                    continue;
                }

                // Along the ring, away from the other one; on the same spot the first of the two goes one way and the second the other.
                float along = dx * -Mathf.Sin(bearing) + dz * Mathf.Cos(bearing);
                float way = Mathf.Abs(along) > 0.001f ? Mathf.Sign(along) : own < i ? -1f : 1f;
                push += way * Mathf.Min(1f, (Spacing - gap) / (Spacing * FullPush));
            }

            bearing = Mathf.Repeat(bearing + Mathf.Clamp(push, -1f, 1f) * TurnRate * deltaTime, Mathf.PI * 2f);
            _stations[own] = new Station { Drone = drone, At = On(prey, radius, bearing) };
            return bearing;
        }

        /// <summary>The point of a ring at a bearing, at the height of its middle.</summary>
        public static Vector3 On(Vector3 middle, float radius, float bearing) =>
            new Vector3(middle.x + Mathf.Cos(bearing) * radius, middle.y, middle.z + Mathf.Sin(bearing) * radius);

        /// <summary>The drone has no prey any more: its station is free.</summary>
        public void Leave(object drone)
        {
            int own = IndexOf(drone);
            if (own >= 0)
            {
                _stations.RemoveAt(own);
            }
        }

        /// <summary>Gives a harvest drone its place at a node: over the ore for the first, beside it for the next. Returns the offset from the node.</summary>
        public Vector3 TakePlace(object drone, int node)
        {
            LeavePlace(drone);
            int slot = 0;
            while (IsTaken(node, slot))
            {
                slot++;
            }

            _places.Add(new Place { Drone = drone, Node = node, Slot = slot });
            return slot == 0 ? Vector3.zero : On(Vector3.zero, NodeRing, slot * NodeStepDegrees * Mathf.Deg2Rad);
        }

        /// <summary>The harvest drone has left its node.</summary>
        public void LeavePlace(object drone)
        {
            for (int i = _places.Count - 1; i >= 0; i--)
            {
                if (_places[i].Drone == drone)
                {
                    _places.RemoveAt(i);
                }
            }
        }

        private bool IsTaken(int node, int slot)
        {
            for (int i = 0; i < _places.Count; i++)
            {
                if (_places[i].Node == node && _places[i].Slot == slot)
                {
                    return true;
                }
            }

            return false;
        }

        private int IndexOf(object drone)
        {
            for (int i = 0; i < _stations.Count; i++)
            {
                if (_stations[i].Drone == drone)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
