using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// A creature's hidden window in data (C2, shared by diggers, and later by camouflage and swimmers): it walks in the
    /// open for a while, shows that it is about to go (the telegraph), and is then out of every gun's aim for a set
    /// time. All zero for a creature that never hides.
    /// </summary>
    [Serializable]
    public struct HiddenWindowSpec
    {
        [Tooltip("Seconds it walks in the open between two windows.")]
        [Min(0f)] public float OpenSeconds;

        [Tooltip("Seconds of telegraph before it is gone (it digs in, the wake starts): still a target.")]
        [Min(0f)] public float WarnSeconds;

        [Tooltip("Seconds it cannot be aimed at. Zero: the creature never hides.")]
        [Min(0f)] public float HiddenSeconds;

        [Tooltip("Share of a blast landing on it while hidden that still reaches it (BOSSES.md's pool rule); zero: nothing does.")]
        [Range(0f, 1f)] public float BlastShare;

        [Tooltip("Share of the first open stretch an individual is shifted by, from its own pace, so a pack does not dive as one.")]
        [Range(0f, 1f)] public float Stagger;

        /// <summary>True when the creature hides at all.</summary>
        public bool Hides => HiddenSeconds > 0f;

        /// <summary>One whole cycle: open, telegraph, hidden.</summary>
        public float CycleSeconds => OpenSeconds + WarnSeconds + HiddenSeconds;

        /// <summary>Share of its walk it cannot be aimed at; what the ledger prices as lost fire time.</summary>
        public float HiddenShare => Hides ? HiddenSeconds / CycleSeconds : 0f;
    }
}
