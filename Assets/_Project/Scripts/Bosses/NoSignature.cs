using System.Collections;
using Game.Combat;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>A boss whose signature is not built yet: it only walks, climbs and dives with the shared body.</summary>
    public sealed class NoSignature : IBossSignature
    {
        public bool WantsOffStructure => false;

        public bool TryLeaveGate(Vector3 land) => true;

        public void Begin()
        {
        }

        public IEnumerator Entrance() => null;

        public IEnumerator NextAct() => null;

        public IEnumerator AtStructure(IStructure structure) => null;

        public void OnRoad(float deltaTime)
        {
        }

        public void Always(float deltaTime)
        {
        }

        public void End()
        {
        }
    }
}
