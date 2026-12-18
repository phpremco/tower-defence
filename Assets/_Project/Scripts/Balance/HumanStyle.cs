using System;

namespace Game.Balance
{
    /// <summary>
    /// The habits of the human player <see cref="HumanPlans"/> plays like (round rHUM): how much of the kill money he counts on,
    /// how far ahead he looks, how much he dislikes stacking guns on road that is already covered, when his first sky gun comes.
    /// Fitted on Remco's own games (W/rHUM/scripts/fit.py); <see cref="Average"/> is that fit, <see cref="Skilled"/> the
    /// player who reads the preview and arms the sky before the flyers come (Hard and Psycho).
    /// </summary>
    [Serializable]
    public sealed class HumanStyle
    {
        /// <summary>Written into the plan's name, so a record says which habits played.</summary>
        public string Name = "human";

        /// <summary>Share of the paper's kill money the plan counts on per wave (the rest is the player's slack).</summary>
        public float IncomeShare = 1f;

        /// <summary>Share of a wave's own kill money he already spends during that wave (he buys while it runs).</summary>
        public float MidWaveShare = 0.5f;

        /// <summary>Coins he keeps in hand before a purchase that is not anti-air.</summary>
        public int KeepCoins;

        /// <summary>Waves ahead a purchase is weighed on: what a gun takes off the coming waves.</summary>
        public int HorizonWaves = 5;

        /// <summary>How much a road cell other guns already reach is worth less, per gun that reaches it.</summary>
        public float OverlapPenalty = 0.15f;

        /// <summary>Extra worth per road pass beyond the first in reach (two roads, or one road twice in a bend).</summary>
        public float MultiPassBonus = 0.25f;

        /// <summary>How much a gun of a kind he already has is worth less, per gun of that kind: he likes a mix.</summary>
        public float VarietyPenalty = 0.15f;

        /// <summary>
        /// The largest share of his ground guns one kind may have (his games: 0.17 to 0.48, mostly about 0.3); the first guns
        /// are therefore all of different kinds.
        /// </summary>
        public float MaxKindShare = 0.35f;

        /// <summary>
        /// Extra worth of a spot on a road's own stretch (cells no other road shares) while few guns guard that road: he puts guns
        /// at the mouth of every road early (ruling 285: "all guns near the nests"), so no road is left open. Divided by one
        /// plus the guns that already reach that road's own stretch.
        /// </summary>
        public float RoadBonus = 1f;

        /// <summary>The share of a road's own stretch, from its mouth, that <see cref="RoadBonus"/> counts: 1 the whole stretch, 0.3 the mouth.</summary>
        public float MouthShare = 1f;

        /// <summary>
        /// How much a spot's worth follows the traffic on the roads it reaches: the share of the ground health of the coming
        /// waves (<see cref="HorizonWaves"/>) that walks them, to this power. 0 = every road counts the same; 1 = a road that
        /// carries a quarter of the walkers is worth a quarter of one that carries them all (he watches where they come from).
        /// </summary>
        public float TrafficWeight;

        /// <summary>
        /// Worth of a road cell behind the first gate on its road, against one in front of it. A standing gate stops the
        /// walkers, so a gun behind it only fires once the gate falls: he fights in front of his gates and keeps a little behind
        /// them as insurance.
        /// </summary>
        public float BehindGateWeight = 0.3f;

        /// <summary>
        /// Extra worth of a spot that reaches the queue before a gate (where walkers stop to bite it) while few guns guard that
        /// gate; divided by one plus the guns that already do. Every gate on a road gets its guns, so none falls unseen.
        /// </summary>
        public float GateBonus = 1f;

        /// <summary>Ground guns standing before he buys the first star for one: early he buys breadth.</summary>
        public int GunsBeforeStars = 5;

        /// <summary>
        /// His taste in guns, as "Id:weight;Id:weight" (a missing id weighs 1): what he builds more or less often than their
        /// worth on paper says. Fitted from the kinds in his games against the plan's (fit.py); empty for none.
        /// </summary>
        public string KindWeights = "Cannon:1.4;Railgun:1.6;Laser:1.5;Cryo:6;AcidSprayer:0.5;PulseRifle:0.95;Tesla:0.65";

        /// <summary>The weight of one kind in <see cref="KindWeights"/>.</summary>
        public float KindWeight(string id)
        {
            foreach (string pair in KindWeights.Split(';'))
            {
                int colon = pair.IndexOf(':');
                if (colon > 0 && pair.Substring(0, colon).Trim() == id && float.TryParse(pair.Substring(colon + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float weight))
                {
                    return weight;
                }
            }

            return 1f;
        }

        /// <summary>Weight on a star against a new gun of the same worth per coin.</summary>
        public float UpgradeBias = 0.5f;

        /// <summary>
        /// He saves for the best purchase when it is worth this many times the best one he can afford now; below it he buys
        /// what the purse holds.
        /// </summary>
        public float Patience = 1.3f;

        /// <summary>
        /// Which waves the sky check reads, relative to the coming one: -1 reacts to the flyers of the wave just fought, 0 reads
        /// the coming wave in the preview, 2 arms two waves ahead.
        /// </summary>
        public int SkyLookahead = -1;

        /// <summary>
        /// Waves after the first flyers before the first sky gun stands: 1 buys it in the wave after they showed up (Remco's
        /// logs: flyers in wave 9, his first sky gun in waves 10 to 12), 0 in the wave they come, -1 one wave before.
        /// </summary>
        public int AirLag = 1;

        /// <summary>The first sky gun stands within this many cells of where the flyers strike the base (Remco's own rule).</summary>
        public float BaseSkyCells = 6f;

        /// <summary>Seconds a flyer stops at a gate under its route to bite it, and at the base: time in reach of a sky gun there.</summary>
        public float GateDwellSeconds = 6f;
        public float BaseDwellSeconds = 10f;

        /// <summary>
        /// Sky guns on a route before the weakest of them gets a star instead of a new one beside it: 1 = raise the one he has
        /// first (Remco's logs: the base Rocket goes to three stars, 2-4 Rockets per game).
        /// </summary>
        public int SkyGunsBeforeStars = 1;

        /// <summary>Air pressure a route's sky guns may face before he adds another (1 = exactly what they can take).</summary>
        public float SkyCeiling = 0.6f;

        /// <summary>The wave he buys the harvest drone in (0: never).</summary>
        public int HarvestWave = 6;

        /// <summary>Share of the level after which he raises the defence gate once (0 or less: never).</summary>
        public float GateUpgradeShare = 0.5f;

        /// <summary>Hand repairs of the gates by the bots' rule, every wave from the second.</summary>
        public bool Repairs = true;

        /// <summary>Highest star (level count) he raises a gun to.</summary>
        public int MaxStars = 3;

        /// <summary>The average player fitted on Remco's games.</summary>
        public static HumanStyle Average() => new HumanStyle();

        /// <summary>The same player who reads the preview: the sky is armed two waves ahead and stars come a little sooner.</summary>
        public static HumanStyle Skilled()
        {
            HumanStyle style = Average();
            style.Name = "skilled";
            style.SkyLookahead = 2;
            style.AirLag = -1;
            style.UpgradeBias = 1.2f;
            style.Patience = 1.5f;
            return style;
        }

        public HumanStyle Copy() => (HumanStyle)MemberwiseClone();
    }
}
