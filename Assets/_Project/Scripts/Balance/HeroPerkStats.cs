namespace Game.Balance
{
    /// <summary>A hero perk as the balance model sees it: how it changes the blaster's pace, the blade's cut and the shot's reach through a file (one changes nothing).</summary>
    public sealed class HeroPerkStats
    {
        public string Id = string.Empty;
        public float IntervalMultiplier = 1f;
        public float ReloadMultiplier = 1f;

        /// <summary>Wide Slash: the creatures one cut of the blade goes through and the share of its damage each after the first takes.</summary>
        public int MeleeTargets = 1;
        public float ExtraTargetShare = 1f;

        /// <summary>Crysium Rounds: the creatures one pistol shot passes through and the share of its damage each after the first takes.</summary>
        public int RangedTargets = 1;
        public float RangedExtraShare = 1f;
    }
}
