using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>S5 round M7b-2: the length lift (BalanceRules.RampLengthWaves, WaveFormula.Lift, WaveSolver.Solve).</summary>
    public sealed class RoundM7b2Tests
    {
        private const int Difficulties = 4;
        private const int Medium = 1;
        private const int Hard = 2;
        private static readonly BalanceRules Rules = BalanceRules.Default;

        [Test]
        public void ALevelOfRampLengthWavesOrFewer_IsNotLifted_ExactlyOne()
        {
            for (int d = 0; d < Difficulties; d++)
            {
                foreach (int waves in new[] { 1, 16, 40, Rules.RampLengthWaves })
                {
                    Assert.IsFalse(WaveFormula.Lifts(Rules, waves));
                    for (int number = 1; number <= waves; number++)
                    {
                        // Exactly one, not "about one": the stored waves of the shorter levels must not move a bit.
                        Assert.AreEqual(1f, WaveFormula.Lift(Rules, d, waves, WaveFormula.Phase(number, waves)));
                    }
                }
            }
        }

        [Test]
        public void ALongLevel_IsLiftedByItsPhase_NothingAtTheFirstWave_AllOfItAtTheLast()
        {
            const int waves = 60;
            for (int d = 0; d < Difficulties; d++)
            {
                Assert.AreEqual(1f, WaveFormula.Lift(Rules, d, waves, 0f), "the opening binds");
                float whole = (float)System.Math.Pow(waves / (double)Rules.RampLengthWaves, Rules.RampLengthPowerFor(d));
                Assert.AreEqual(whole, WaveFormula.Lift(Rules, d, waves, 1f), 1e-5f);
                float before = 1f;
                for (int number = 2; number <= waves; number++)
                {
                    float lift = WaveFormula.Lift(Rules, d, waves, WaveFormula.Phase(number, waves));
                    Assert.Greater(lift, before, $"difficulty {d} wave {number}");
                    before = lift;
                }
            }

            // The numbers of the plan: Medium and Hard x1.54 at the end of 60 waves and x1.17 of 50, Easy x1.24 of 60.
            Assert.AreEqual(1.54f, WaveFormula.Lift(Rules, Medium, 60, 1f), 0.005f);
            Assert.AreEqual(1.17f, WaveFormula.Lift(Rules, Hard, 50, 1f), 0.005f);
            Assert.AreEqual(1.24f, WaveFormula.Lift(Rules, 0, 60, 1f), 0.005f);
        }

        [Test]
        public void AWaveOnTheCeiling_KeepsTheWholeLift()
        {
            // A heavy peak on the last wave stands on the ceiling; the lift is outside it.
            float capped = WaveFormula.WalkIn(Rules, Medium, 1f, 1f, WaveComposer.Kind.Heavy, false, false, true);
            Assert.AreEqual(Rules.DifficultyScaleFor(Medium) * Rules.WaveCeiling, capped, 1e-4f, "the case is not on the ceiling");
            float lifted = capped * WaveFormula.Lift(Rules, Medium, 60, 1f);
            Assert.Greater(lifted, Rules.DifficultyScaleFor(Medium) * Rules.WaveCeiling * 1.5f);
        }

        [Test]
        public void TheSolve_LiftsEveryGroundWaveOfALongLevel_AndNoRaid_AndNoShorterLevel()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            Assert.IsNotNull(loaded.Catalog, "Run Tools/Generate/Scenes and Starter Data first.");
            CampaignModel model = loaded.Model;
            BalanceRules flat = model.Rules.Copy();
            flat.RampLengthWaves = 0;
            int lifted = 0, raids = 0, shortWaves = 0;
            foreach (WaveScriptSpec script in WaveScripts.All)
            {
                int index = model.IndexOf(script.Key);
                if (index < 0)
                {
                    continue;
                }

                // Sets the flyer floors the stored waves were solved with.
                model.BuildWaves(index, script, out _);
                for (int d = 0; d < Difficulties; d++)
                {
                    float spawn = model.Difficulties[d].Health * model.Facts[index].HealthScale;
                    int second = model.Facts[index].SecondRoad;
                    WaveSolver.Solution with = WaveSolver.Solve(script, model.Enemies, d, second, model.Rules, script.TargetScaleFor(d), model.ContinentIndexOf(index), spawn);
                    WaveSolver.Solution without = WaveSolver.Solve(script, model.Enemies, d, second, flat, script.TargetScaleFor(d), model.ContinentIndexOf(index), spawn);
                    for (int i = 0; i < script.Waves; i++)
                    {
                        int number = i + 1;
                        bool raid = WaveComposer.KindOf(script, d, number) == WaveComposer.Kind.Air && WaveComposer.BossOn(script, d, number) == null;
                        if (!WaveFormula.Lifts(model.Rules, script.Waves))
                        {
                            Assert.AreEqual(without.Healths[i], with.Healths[i], $"{script.Key} d{d} wave {number}: a level of {script.Waves} waves moved");
                            shortWaves++;
                        }
                        else if (raid)
                        {
                            Assert.AreEqual(without.Healths[i], with.Healths[i], $"{script.Key} d{d} wave {number}: a raid was lifted");
                            raids++;
                        }
                        else
                        {
                            float lift = WaveFormula.Lift(model.Rules, d, script.Waves, WaveFormula.Phase(number, script.Waves));
                            // Both are rounded to three decimals.
                            Assert.AreEqual(without.Healths[i] * lift, with.Healths[i], 0.0011f * lift + 0.0006f, $"{script.Key} d{d} wave {number}");
                            lifted++;
                        }
                    }
                }
            }

            Assert.Greater(shortWaves, 0);
            Assert.Greater(lifted, 0, "no level is longer than RampLengthWaves: the test reads nothing");
            Assert.Greater(raids, 0, "the long levels have raids");
        }

        [Test]
        public void TheLift_IsInTheInputHash()
        {
            string Hash(BalanceRules rules) => InputHash.Of(new CampaignModel { Rules = rules });

            BalanceRules same = Rules.Copy();
            BalanceRules longer = Rules.Copy();
            longer.RampLengthWaves = Rules.RampLengthWaves + 5;
            BalanceRules steeper = Rules.Copy();
            // A new array: Copy() shares the arrays of the rules it was made from.
            steeper.RampLengthPower = new[] { 1f, 1f, 1f, 1f };
            Assert.AreEqual(Hash(Rules), Hash(same), "the same rules, the same hash");
            Assert.AreNotEqual(Hash(Rules), Hash(longer), "a calibration stamped on another lift length must read as stale");
            Assert.AreNotEqual(Hash(Rules), Hash(steeper), "and on another power");
        }
    }
}
