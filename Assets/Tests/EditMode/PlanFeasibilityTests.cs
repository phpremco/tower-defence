using System.Collections.Generic;
using System.IO;
using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Ruling 256: what the plan search knows of a boss raid and of a boss that is still waves away, and the file its cells travel in.</summary>
    public sealed class PlanFeasibilityTests
    {
        private const float Bar = 1000f;
        private const float Plate = 200f;
        private const float Share = 0.3f;

        [Test]
        public void Raid_TakesItsShareFromThePlateFirst_AndTheFinaleBringsTheRest()
        {
            List<WaveSpec> waves = Waves();
            IReadOnlyList<WaveSpec> fought = new BossRaidFacts { Wave = 2, Share = Share, Delay = 4f }.Fought(waves);
            EnemyStats raider = BossOf(fought[1]);
            EnemyStats worn = BossOf(fought[3]);
            Assert.AreEqual(Plate, raider.Armor, 0.01f, "the plate goes first");
            Assert.AreEqual(Share * Bar, raider.EffectiveHealth, 0.01f, "the raid ends at its share of the bar");
            Assert.AreEqual((1f - Share) * Bar, worn.EffectiveHealth, 0.01f, "the fight starts without what the raid took");
            Assert.AreEqual(0, raider.Reward, "a raid pays no bounty");
            Assert.AreEqual(Bar, BossOf(waves[3]).EffectiveHealth, 0.01f, "the level's own waves are not touched");
            Assert.AreEqual(1, waves[1].Groups.Count, "the level's own waves are not touched");
        }

        [Test]
        public void NoRaid_AndNoLead_GiveTheSameListBack()
        {
            List<WaveSpec> waves = Waves();
            Assert.AreSame(waves, new BossRaidFacts().Fought(waves));
            Assert.AreSame(waves, BossForesight.Of(waves, 0));
        }

        [Test]
        public void Foresight_GrowsToTheBossItsWave()
        {
            IReadOnlyList<WaveSpec> seen = BossForesight.Of(Waves(), 2);
            Assert.IsFalse(BossForesight.HasBoss(seen[0]), "three waves away is past a lead of two");
            Assert.AreEqual(Bar / 3f, BossOf(seen[1]).EffectiveHealth, 0.1f);
            Assert.AreEqual(Bar * 2f / 3f, BossOf(seen[2]).EffectiveHealth, 0.1f);
            Assert.AreEqual(Bar, BossOf(seen[3]).EffectiveHealth, 0.01f);
        }

        [Test]
        public void March_IsFoldedIntoTheFinaleBossByItsShareOfTheBar()
        {
            List<WaveSpec> waves = Waves();
            var march = new BossMarchFacts { Below = 0.5f, Pace = 1.4f, GateFactor = 1.5f, DamageTaken = 2f };
            EnemyStats marching = BossOf(PlanCell.Fought(waves, new BossRaidFacts(), march)[3]);
            Assert.AreEqual(Bar * 0.75f, marching.EffectiveHealth, 0.01f, "half the bar counts half");
            Assert.AreEqual(1.2f, marching.Speed, 0.001f);
            Assert.AreEqual(Bar, BossOf(waves[3]).EffectiveHealth, 0.01f, "the level's own waves are not touched");
            Assert.AreSame(waves, PlanCell.Fought(waves, new BossRaidFacts(), new BossMarchFacts()), "no raid and no march");
        }

        [Test]
        public void CellFile_BringsBackWhatWasWritten()
        {
            var cell = new PlanCell { LevelKey = "Level_Test", Node = 3, Difficulty = 2, Waves = Waves(), Raid = new BossRaidFacts { Wave = 2, Share = Share } };
            cell.RoleGuns.Add(new[] { "Cannon", "Railgun" });
            var stream = new MemoryStream();
            PlanCellGraph.Write(stream, cell);
            stream.Position = 0;
            PlanCell read = PlanCellGraph.Read<PlanCell>(stream, typeof(PlanCell).Assembly);
            Assert.AreEqual("Level_Test", read.LevelKey);
            Assert.AreEqual(4, read.Waves.Count);
            Assert.AreEqual(Bar, BossOf(read.Waves[3]).EffectiveHealth, 0.01f);
            Assert.AreSame(read.Waves[0].Groups[0].Enemy, read.Waves[1].Groups[0].Enemy, "one creature of the model stays one creature");
            Assert.AreEqual("Railgun", read.RoleGuns[0][1]);
            Assert.AreEqual(Share, read.Raid.Share);
            Assert.AreEqual(stream.Length, stream.Position, "nothing is left over");
        }

        private static List<WaveSpec> Waves()
        {
            var walker = new EnemyStats { Id = "Walker", Health = 10f, Reward = 1 };
            var boss = new EnemyStats { Id = "Boss", Health = Bar - Plate, Armor = Plate, Reward = 50, IsBoss = true, IsContinentBoss = true };
            var waves = new List<WaveSpec>();
            for (int i = 1; i <= 4; i++)
            {
                var wave = new WaveSpec { Number = i };
                wave.Groups.Add(new GroupSpec { Enemy = walker, Count = 5 });
                waves.Add(wave);
            }

            waves[3].Groups.Add(new GroupSpec { Enemy = boss, Count = 1 });
            return waves;
        }

        private static EnemyStats BossOf(WaveSpec wave) => wave.Groups.Find(g => g.Enemy.IsBoss).Enemy;
    }
}
