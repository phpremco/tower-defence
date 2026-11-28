namespace Game.Levels
{
    /// <summary>What a level does on its own during its waves (S5, <see cref="LevelEvent"/>). Values are only ever appended.</summary>
    public enum LevelEventKind
    {
        /// <summary>A strike lands on a marked cell every wave: the guns round it fall silent for a while, a gun that runs on charge feeds on it.</summary>
        Lightning = 0,

        /// <summary>The waves of the span run as one: each starts the moment the one before has sent its last creature out.</summary>
        Surge = 1,

        /// <summary>A squall hides what is coming: the next-wave preview, the split per road and the lean call are blank for the waves of the span.</summary>
        Whiteout = 2,

        /// <summary>A colony pod lands on a marked cell once a wave of the span has sent its last creature out: coins and drone energy.</summary>
        SupplyDrop = 3,

        /// <summary>The ground shakes during a wave of the span: a rumble, then one jolt. Nothing takes damage.</summary>
        Quake = 4,

        /// <summary>
        /// The last boss of the level shows itself on a cell during a wave of the span: the spot is marked (the
        /// telegraph), it surfaces there, stands exposed for its window and dives (level 20). The schedule gives the
        /// mark and the surfacing; the boss director runs the cameo's timeline from them (S5 M1). The boss's body, its
        /// weak point and its cue are built with the Gravemaw finale (S5 3.8).
        /// </summary>
        BossCameo = 5,
    }
}
