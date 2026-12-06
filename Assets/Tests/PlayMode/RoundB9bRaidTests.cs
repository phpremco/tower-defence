using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round B9b (rulings 196, 197) on level 20, Medium, from the real start (<see cref="RoundP2Field"/>): the raid. On
    /// the raid's wave the alarm goes and the level's last boss breaks out within the first cells of its road in one
    /// held scene that ends with its roar, heard once; from then everything is live. It goes on to the gates and leaves
    /// alive only once its share of the bar is gone (ruling 205): no kill, no bounty, no pack, the level running. In the last
    /// wave it comes back at the road's start with exactly what it left with, and only then do its packs come.
    /// The waves here are a quiet first wave (one creature, late, on the other road) that the raid comes on, and the
    /// boss's own wave after it. Only in a worker copy.
    /// </summary>
    public sealed class RoundB9bRaidTests
    {
        private const string SkitterPath = "Assets/_Project/Data/Enemies/Skitter.asset";
        private const float Lethal = 1e9f;
        // Game seconds before the quiet wave's one creature comes: the raid (alarm, entrance, the walk to its first gate, dive) is over well before.
        private const float QuietSeconds = 110f;
        // TEST FIX (ruling 209): for the case in which its own wave must start while it is still at its first gate. On a
        // field without guns it walks to the base in about 180 s, so the long quiet wave leaves no time for a pack.
        private const float ShortQuietSeconds = 30f;
        private const int SouthRoadPath = 3;
        // Cells past the data's break-out place within which it must have broken the ground (the frozen plan's bar).
        private const float EntranceSlack = 1.5f;
        // Game seconds a raid may go on past its stay: the act it is in when its time is up, and its dive.
        private const float LeaveSlack = 12f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly RoundP2Field _f = new RoundP2Field();
        private RoundB9Field _b;
        private readonly List<Enemy> _others = new List<Enemy>();
        private readonly List<Vector3> _surfaced = new List<Vector3>();
        private readonly List<bool> _roaredHeld = new List<bool>();
        private readonly List<(float Body, float Armour)> _bossCameWith = new List<(float, float)>();
        private int _alarms;
        private int _bossKills;
        private int _raidsEnded;
        private BurrowSignature _heard;

        private List<RoundP2FrameLog.Entry> Frames => _f.Log.Frames;

        private BossRaid Raid => _f.Director.Raid;

        [OneTimeSetUp]
        public void OnlyInAWorkerCopy() => SaveGuard.AssertIsolated();

        [SetUp]
        public void CountProblems()
        {
            _f.CountProblems();
            _b = new RoundB9Field(_f);
        }

        [TearDown]
        public void CleanUp() => _f.CleanUp();

        // ---------------------------------------------------------------- helpers

        private static WaveDefinition QuietWave(float seconds)
        {
            var skitter = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(SkitterPath);
            Assert.IsNotNull(skitter);
            return new WaveDefinition(new[]
            {
                new SpawnGroup { Enemy = skitter, Count = 1, PathIndex = SouthRoadPath, Source = SpawnSource.Gate, Interval = 1f, Delay = seconds },
            });
        }

        private static void RaidOnTheFirstWave(SerializedObject level)
        {
            level.FindProperty("_bossRaid.Wave").intValue = 1;
            level.FindProperty("_bossRaid.PathIndex").intValue = 0;
        }

        // The level with the raid on its first wave, live, at the third speed, everything that is told being counted.
        private IEnumerator LoadTheRaid(float quietSeconds = QuietSeconds)
        {
            _others.Clear();
            _surfaced.Clear();
            _roaredHeld.Clear();
            _bossCameWith.Clear();
            _alarms = _bossKills = _raidsEnded = 0;
            _heard = null;
            yield return _f.Load(RaidOnTheFirstWave, seen: true, before: new[] { QuietWave(quietSeconds) });
            _b.Reset();
            Assert.AreEqual(1, _f.Context.Level.BossRaid.Wave, "the raid is not on the first wave");
            _f.Context.BossWaveStarted.Subscribe(() => _alarms++);
            _f.Context.BossRaidEnded.Subscribe(at => _raidsEnded++);
            _f.Context.BossRoared.Subscribe(roar => _roaredHeld.Add(_f.Context.FocusActive));
            _f.Context.EnemyKilled.Subscribe(enemy => _bossKills += enemy.Definition.Boss != null ? 1 : 0);
            _f.Context.EnemySpawned.Subscribe(OnSpawned);
            yield return _f.Deploy();
            _f.Speed(2);
        }

        // The director of bosses and the fixture heard of it first: a boss is read as it was sent, anything else is noted.
        private void OnSpawned(Enemy enemy)
        {
            if (enemy.Definition.Boss == null)
            {
                _others.Add(enemy);
                return;
            }

            _bossCameWith.Add((enemy.Health.Current, enemy.Health.Armor));
            // A pooled boss keeps its signature: listened to once.
            if (enemy.GetComponent<ContinentBossBrain>().Signature is BurrowSignature burrow && burrow != _heard)
            {
                _heard = burrow;
                burrow.Surfaced += _surfaced.Add;
            }
        }

        // Nothing but the boss walks: what the quiet wave and the boss's own wave send is killed as it comes.
        private void KillTheOthers()
        {
            for (int i = _others.Count - 1; i >= 0; i--)
            {
                if (_others[i] != null && _others[i].IsAlive)
                {
                    _others[i].Health.TakeDamage(Lethal);
                }

                _others.RemoveAt(i);
            }
        }

        private IEnumerator ThroughTheRaidsEntrance()
        {
            yield return _f.SkippingLinesUntil(() => Raid.Underway && _f.Boss != null, "the raid's boss");
            Assert.IsTrue(_f.Brain.IsRaid, "the boss on the field is not marked a raider");
            yield return _f.UntilAsked(1);
            yield return _f.UntilLanded(1);
            yield return null;
        }

        private IEnumerator UntilTheRaidIsOver() => _f.SkippingLinesUntil(() =>
        {
            KillTheOthers();
            return Raid.Left >= 1 || _f.Context.Outcome != LevelOutcome.Running;
        }, "the raid's end");

        // The player of effects lives in an assembly the tests do not see: found and read by name.
        private static object SfxPlayer()
        {
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>())
            {
                if (behaviour.GetType().Name == "SfxPlayer")
                {
                    return behaviour;
                }
            }

            Assert.Fail("no SfxPlayer in the level");
            return null;
        }

        private static T Read<T>(object owner, string property) => (T)owner.GetType().GetProperty(property, Hidden).GetValue(owner);

        private void BrokeOutAtTheRoadsStart(Vector3 at, string which)
        {
            int lane = _b.LaneOf(at, out float progress);
            Assert.AreEqual(0, lane, which + ": not on the north road");
            float cells = RoundP2Field.GravemawDefinition.Boss.Burrow.EntranceRoadCells;
            Assert.LessOrEqual(progress, (cells + EntranceSlack) * _f.Cell, which + ": it broke out further into its road than its data says");
        }

        // ---------------------------------------------------------------- the cases

        // Catches a raid without an alarm, a break-out anywhere but the first cells of its road, an entrance that is not
        // one held scene, a roar that is not told or not heard exactly once, a roar muted by the scene, and a pack or a
        // second scene during the raid.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator TheRaid_BreaksOutAtTheStartOfItsRoad_InOneHeldScene_ThatEndsWithOneRoar_Heard()
        {
            yield return LoadTheRaid();
            object sfx = SfxPlayer();
            Assert.AreEqual(0, Read<int>(sfx, "RoarsHeard"), "a roar before any boss");
            yield return ThroughTheRaidsEntrance();
            int landed = Frames.Count;

            Assert.AreEqual(1, _alarms, "the boss alarm was not told once");
            Assert.AreSame(RoundP2Field.GravemawDefinition, _f.Context.ComingBoss, "the HUD does not name it");
            Assert.AreEqual(1, _f.Director.Scenes.Asked, "its entrance was not one scene");
            CollectionAssert.AreEqual(new[] { true }, _f.ScenesBegun, "its scene was not begun as an entrance");
            Assert.AreEqual(1, _surfaced.Count, "it broke the ground once");
            BrokeOutAtTheRoadsStart(_surfaced[0], "the raid");
            Assert.AreEqual(1, _roaredHeld.Count, "one roar clip, told once");
            Assert.IsTrue(_roaredHeld[0], "it did not roar inside its held scene");
            Assert.AreEqual(1, Read<int>(sfx, "RoarsHeard"), "one roar sound for one roar clip");
            Assert.Greater(Read<float>(sfx, "LastRoarLevel"), 0f, "the roar went out muted");
            Assert.Greater(AudioListener.volume, 0f, "the listener is muted");
            Assert.IsFalse(AudioListener.pause, "the listener is paused");
            AudioClip clip = Read<AudioClip>(sfx, "LastRoarClip");
            SoundSet roars = RoundP2Field.GravemawDefinition.Voice.Roars;
            Assert.IsTrue(clip == roars[0] || clip == roars[1], "the sound is not one of its recorded roars");

            // TEST FIX (ruling 205): no stay ends the raid, so its share of the bar is taken off it here.
            yield return _f.UntilState("Road");
            _f.LowerBarTo(_f.Boss.Health.BarFraction * (1f - RoundP2Field.GravemawDefinition.Boss.Raid.BarShare) - 0.01f);
            yield return UntilTheRaidIsOver();
            Assert.AreEqual(1, Raid.Left, "the raid did not end with it leaving");
            for (int i = landed; i < Frames.Count; i++)
            {
                Assert.IsFalse(Frames[i].InScene, $"frame {i}: the boss is in a scene after its entrance");
            }

            Assert.AreEqual(1, _f.Director.Scenes.Asked, "a scene beyond the entrance's");
            Assert.AreEqual(1, Read<int>(sfx, "RoarsHeard"), "a roar sound without a roar clip");
            Assert.AreEqual(0, _f.Director.Support.PacksSent, "a support pack during the raid");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches a raid that time or the road ends (it must reach its first gate with its bar whole), one that never ends
        // at its share, a boss killed or paid for by leaving, a level that ends, an alarm that stays on, and a carry that
        // is not what it left with.
        // TEST FIX (ruling 205): a raid has no stay and keeps no distance from the base; only its share of the bar ends it.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator TheRaid_HasNoStay_ItGoesOnToItsGate_AndLeavesOnlyAtItsShare_Alive_Unpaid_AndTheLevelGoesOn()
        {
            yield return LoadTheRaid();
            yield return ThroughTheRaidsEntrance();
            BossRaidPower power = RoundP2Field.GravemawDefinition.Boss.Raid;
            float baseHealth = _f.Context.BaseHealth.Current;
            int money = _f.Context.Wallet.Money;
            float startBar = _f.Boss.Health.BarFraction;
            float body = 0f;
            float armour = 0f;
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _f.Brain.OnStructure || Raid.Left >= 1 || _f.Context.Outcome != LevelOutcome.Running;
            }, "its first gate");

            Assert.IsTrue(_f.Brain.OnStructure, "it did not go on to a gate");
            Assert.AreEqual(0, Raid.Left, "it left with its bar whole");
            Assert.IsTrue(Raid.Underway, "the raid is not underway at its gate");
            Assert.Less(startBar - _f.Boss.Health.BarFraction, power.BarShare * startBar, "its share was gone already: the walk proves nothing");
            float upAtTheGate = _f.Signature.RaidSecondsUp;
            Assert.Greater(upAtTheGate, 0f, "its seconds up are not counted");

            _f.LowerBarTo(startBar * (1f - power.BarShare) - 0.01f);
            float leftAt = Time.time;
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                if (Raid.Underway && _f.Boss.IsAlive)
                {
                    body = _f.Boss.Health.Current;
                    armour = _f.Boss.Health.Armor;
                }

                return Raid.Left >= 1 || _f.Context.Outcome != LevelOutcome.Running;
            }, "the raid's end");

            Assert.AreEqual(1, Raid.Left, "it did not leave");
            Assert.AreEqual(1, _raidsEnded, "the field was not told once that it left");
            Assert.LessOrEqual(Time.time - leftAt, LeaveSlack, "it stayed long past its share");
            Assert.AreEqual(1, _f.Brain.Record.WentUnder, "it did not dive away");

            Assert.IsFalse(_f.Boss.IsAlive, "it is still on the field");
            Assert.IsFalse(_f.Boss.Health.IsDead, "it was killed");
            Assert.AreEqual(0, _bossKills, "a boss kill was told");
            Assert.AreEqual(0, _f.Context.BossesAlive);
            Assert.AreEqual(money, _f.Context.Wallet.Money, "its leaving paid");
            Assert.AreEqual(baseHealth, _f.Context.BaseHealth.Current, "the base was bitten");
            Assert.AreEqual(LevelOutcome.Running, _f.Context.Outcome);
            Assert.IsFalse(_f.Context.BossWave, "the wave still reads as a boss wave");
            Assert.IsNull(_f.Context.ComingBoss, "the HUD still names it");
            Assert.IsTrue(_f.Context.BossCarry.TryGet(RoundP2Field.GravemawDefinition, out float carriedBody, out float carriedArmour), "nothing was carried");
            Assert.AreEqual(body, carriedBody, 0.01f, "the carried body is not what it left with");
            Assert.AreEqual(armour, carriedArmour, 0.01f, "the carried armour is not what it left with");
            Assert.AreEqual(0, _f.Director.Support.PacksSent, "a support pack during the raid");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Ruling 207. Catches a second boss sent while the raider is still up, a raider whose bar is reset or carried, one
        // that still leaves at its share, packs that never start for it, and an alarm or a carry left behind.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator StillUpWhenItsOwnWaveStarts_ItIsThatWavesBoss_NoSecondOneComes_ItsBarStays_AndItsPacksStart()
        {
            yield return LoadTheRaid(ShortQuietSeconds);
            yield return ThroughTheRaidsEntrance();
            BossRaidPower power = RoundP2Field.GravemawDefinition.Boss.Raid;
            Enemy raider = _f.Boss;
            float startBar = raider.Health.BarFraction;
            float max = raider.Health.Max + raider.Health.ArmorMax;
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _f.Context.WaveNumber >= 2 || Raid.Left >= 1 || _f.Context.Outcome != LevelOutcome.Running;
            }, "its own wave");
            Assert.AreEqual(LevelOutcome.Running, _f.Context.Outcome, "the level ended: this proves nothing");
            Assert.AreEqual(0, Raid.Left, "it left before its own wave: this proves nothing");
            float barAtItsWave = raider.Health.BarFraction;
            Assert.Greater(barAtItsWave, startBar * (1f - power.BarShare), "its share was gone already: this proves nothing");

            // Its wave sends its boss a moment in: the packs it only has in its fight tell that the moment has been.
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _f.Director.Support.PacksSent >= 1 || _f.Context.Outcome != LevelOutcome.Running;
            }, "its first pack");
            Assert.AreEqual(LevelOutcome.Running, _f.Context.Outcome, "the level ended before a pack came");
            Assert.AreEqual(1, _bossCameWith.Count, "a second boss was sent");
            Assert.AreEqual(1, _f.Context.BossesAlive);
            Assert.AreSame(raider, _f.Boss, "the boss on the field is not the raider");
            Assert.IsTrue(raider.IsAlive, "the raider is gone");
            Assert.IsFalse(_f.Brain.IsRaid, "it is still marked a raider");
            Assert.IsFalse(Raid.Underway, "the raid is still underway");
            Assert.AreEqual(1, Raid.Kept, "the raid did not end with it staying");
            Assert.AreEqual(0, _raidsEnded, "the field was told it left");
            Assert.AreEqual(max, raider.Health.Max + raider.Health.ArmorMax, 0.01f, "its bar was made anew");
            Assert.LessOrEqual(raider.Health.BarFraction, barAtItsWave + 1e-4f, "its bar was filled");
            Assert.IsFalse(_f.Context.BossCarry.TryGet(RoundP2Field.GravemawDefinition, out _, out _), "something was carried");
            Assert.IsTrue(_f.Context.BossWave, "its wave does not read as a boss wave");
            Assert.AreSame(RoundP2Field.GravemawDefinition, _f.Context.ComingBoss, "the HUD does not name it");

            // Its share of the bar no longer sends it away: it is in its fight.
            _f.LowerBarTo(Mathf.Min(raider.Health.BarFraction, startBar * (1f - power.BarShare)) - 0.02f);
            float until = Time.time + LeaveSlack;
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return Time.time >= until || _f.Context.Outcome != LevelOutcome.Running;
            }, "the seconds a raider would need to leave");
            Assert.AreEqual(0, Raid.Left, "it left at its share in its own wave");
            Assert.IsTrue(raider.IsAlive, "it is off the field");
            Assert.AreEqual(1, _bossCameWith.Count, "a second boss was sent");
            Assert.AreEqual(0, _bossKills, "a boss kill was told");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches a raid that sits out its lost share of the bar, a fight that starts with a full bar or with other numbers
        // than it left with, a return that is not a held entrance at the road's start with its roar, and packs that come
        // before the fight or never.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator AtItsShareOfTheBar_ItLeaves_AndItsFightStartsAtTheRoadsStart_WithWhatItLeftWith_AndOnlyThenPacks()
        {
            yield return LoadTheRaid();
            object sfx = SfxPlayer();
            yield return ThroughTheRaidsEntrance();
            BossRaidPower power = RoundP2Field.GravemawDefinition.Boss.Raid;
            yield return _f.UntilState("Road");
            Assert.IsFalse(_f.Signature.Window.IsOpen, "the window is still open: the bar would break it");
            float startBar = _f.Boss.Health.BarFraction;
            Assert.AreEqual(1, _bossCameWith.Count);
            float full = _bossCameWith[0].Body + _bossCameWith[0].Armour;
            // TEST FIX (ruling 205): the share is of the bar it came with; no stay is left to rule out.
            _f.LowerBarTo(startBar * (1f - power.BarShare) - 0.01f);
            yield return UntilTheRaidIsOver();

            Assert.AreEqual(1, Raid.Left, "it did not leave");
            Assert.AreEqual(0, _bossKills, "a boss kill was told");
            Assert.AreEqual(LevelOutcome.Running, _f.Context.Outcome);
            Assert.IsTrue(_f.Context.BossCarry.TryGet(RoundP2Field.GravemawDefinition, out float body, out float armour), "nothing was carried");
            Assert.LessOrEqual((body + armour) / full, startBar * (1f - power.BarShare), "it left with more than its share allows");
            Assert.AreEqual(0, _f.Director.Support.PacksSent, "a support pack during the raid");

            // Its own wave: it comes back, and nothing of the raid is forgotten.
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _bossCameWith.Count >= 2 || _f.Context.Outcome != LevelOutcome.Running;
            }, "its return in its own wave");
            Assert.AreEqual(2, _bossCameWith.Count, "it did not come back");
            Assert.IsFalse(_f.Brain.IsRaid, "its fight is marked a raid");
            Assert.AreEqual(body, _bossCameWith[1].Body, 0.01f, "its fight did not start with the body it left with");
            Assert.AreEqual(armour, _bossCameWith[1].Armour, 0.01f, "its fight did not start with the armour it left with");
            Assert.AreEqual(full, _f.Boss.Health.Max + _f.Boss.Health.ArmorMax, 0.5f, "its full bar differs between raid and fight");
            Assert.AreEqual(0, _f.Director.Support.PacksSent, "a pack before it stood on its road");
            yield return _f.UntilAsked(2);
            yield return _f.UntilLanded(2);
            yield return null;

            Assert.AreEqual(2, _f.Director.Scenes.Asked, "its return was not one scene");
            CollectionAssert.AreEqual(new[] { true, true }, _f.ScenesBegun, "its return was not begun as an entrance");
            Assert.AreEqual(2, _surfaced.Count, "it broke the ground once a visit");
            BrokeOutAtTheRoadsStart(_surfaced[1], "the return");
            CollectionAssert.AreEqual(new[] { true, true }, _roaredHeld, "one roar inside each held entrance");
            Assert.AreEqual(2, Read<int>(sfx, "RoarsHeard"), "one roar sound a roar clip");
            Assert.AreEqual(2, _alarms, "the boss alarm: once for the raid, once for its wave");

            BossSupportRow row = RoundP2Field.GravemawDefinition.Boss.Support.RowFor(_f.Context.Difficulty.name);
            Assert.IsNotNull(row, "no support row for this difficulty");
            yield return _f.SkippingLinesUntil(() => _f.Director.Support.PacksSent >= 1 || _f.Context.Outcome != LevelOutcome.Running, "the first pack of its fight");
            Assert.GreaterOrEqual(_f.Director.Support.PacksSent, 1, "no pack in its fight");
            Assert.AreEqual(0, Raid.Underway ? 1 : 0, "a raid is still under way");
            Assert.AreEqual(1, Raid.Left, "a second raid");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }
    }
}
