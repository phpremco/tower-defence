using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>One small pack of ordinary creatures that comes in while a boss lives.</summary>
    [Serializable]
    public sealed class BossSupportPack
    {
        [SerializeField] private BossSupportMember[] _members = new BossSupportMember[0];

        public BossSupportMember[] Members => _members ?? new BossSupportMember[0];

        /// <summary>How many creatures the pack sends.</summary>
        public int Size
        {
            get
            {
                int size = 0;
                foreach (BossSupportMember member in Members)
                {
                    size += member.Enemy != null ? Mathf.Max(0, member.Count) : 0;
                }

                return size;
            }
        }
    }
}
