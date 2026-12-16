using System.Collections;
using System.Collections.Generic;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// S5 round P2 (rulings 177, 178 and 180, PLAN rP2 section 7): the Gravemaw's fight on level 20 Medium as the package
    /// builds it: a burrow called off by a broken window, and its blows on the guns beside its road. Round B9 (ruling 193)
    /// made a burrow on this level a lane switch, so the cases about a trip to a spot, a hunt on its own road and their
    /// held scenes went; what replaced them is in <see cref="RoundB9FightTests"/>. The field is set up the way a player
    /// could have it (a gate wrecked, a sky gun built, which never shoots the boss, so the bar stays where the test puts
    /// it); the bar is lowered straight on its health. The escort is killed once the boss stands, so no other creature
    /// touches a gun. Only in a worker copy.
    /// </summary>
    public sealed class RoundP2FightTests
    {
        private const float Lethal = 1e9f;
        private const float BarkCooldown = 14f;
        private const float WindowHit = 0.02f;
        private const float WalkAfterStop = 5f;
        // TEST FIX (ruling 187): cells between gate 1 and the post Spencer is sent to.
        private const float SpencerAwayFromGate = 4f;

        // Two frames of game time at 1x: a blow lands on the frame its countdown runs out.
        private const float FrameSlack = 0.12f;

        private readonly RoundP2Field _f = new RoundP2Field();

        private List<RoundP2FrameLog.Entry> Frames => _f.Log.Frames;

        [OneTimeSetUp]
        public void OnlyInAWorkerCopy() => SaveGuard.AssertIsolated();

        // TEST FIX (ruling 196): these cases are about the entrance under the colony rig; see GravemawArrival.
        [SetUp]
        public void EnterUnderTheRig() => GravemawArrival.UseTheRig();

        [TearDown]
        public void EnterAsItsDataSays() => GravemawArrival.Restore();

        [SetUp]
        public void CountProblems() => _f.CountProblems();

        [TearDown]
        public void CleanUp() => _f.CleanUp();

        // ---------------------------------------------------------------- helpers

        private IEnumerator ThroughTheEntrance()
        {
            yield return _f.Deploy();
            _f.Speed(2);
            yield return _f.UntilAsked(1);
            yield return _f.UntilLanded(1);
            yield return null;
        }

        // The escort is gone, so only the boss can touch a gun or a gate.
        private void KillTheEscort()
        {
            foreach (Enemy enemy in Object.FindObjectsByType<Enemy>())
            {
                if (enemy != _f.Boss && enemy.IsAlive)
                {
                    enemy.Health.TakeDamage(Lethal);
                }
            }
        }

        // TEST FIX (ruling 187): Spencer guards gate 1, and the hits that wreck it reach him first. A player sends him to another
        // post first (Commander.MoveTo, which lets go of the gate at once), so the wreck leaves him standing and his words count.
        private void WreckGateOneWithSpencerAway()
        {
            Tower gate = _f.Gates()[0];
            Commander hero = _f.Context.Hero;
            Assert.IsNotNull(hero, "no Spencer");
            Assert.IsFalse(hero.IsDown, "Spencer is down before the wreck");
            int away = -1;
            for (int i = 0; i < hero.PostCount && away < 0; i++)
            {
                if (RoundP2Field.Flat(hero.StandAt(i), gate.Position) > SpencerAwayFromGate * _f.Cell)
                {
                    away = i;
                }
            }

            Assert.GreaterOrEqual(away, 0, "no post away from gate 1");
            hero.MoveTo(away);
            RoundP2Field.Wreck(gate);
            AssertSpencerUp("the wreck took Spencer down");
        }

        // TEST FIX (ruling 187): a "said nothing" or "said it" only proves something while Spencer can speak.
        private void AssertSpencerUp(string what)
        {
            Assert.IsTrue(_f.Context.Hero != null && !_f.Context.Hero.IsDown, what);
        }

        private IEnumerator WaitGameSeconds(float seconds)
        {
            float until = Time.time + seconds;
            yield return _f.SkippingLinesUntil(() => Time.time >= until, seconds + " game seconds");
        }

        // ---------------------------------------------------------------- the cases

        // Catches a burrow that a broken window calls off but that still counts, barks or hides.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator ACalledOffBurrow_IsARoar_AndSpencerSaysNothing()
        {
            yield return _f.Load(seen: true);
            yield return ThroughTheEntrance();
            KillTheEscort();
            Assert.IsTrue(_f.Signature.Window.IsOpen, "its window is not open after the entrance");
            float full = _f.Boss.Health.Max + _f.Boss.Health.ArmorMax;
            for (int i = 0; i < 100 && !_f.Signature.Window.IsBroken; i++)
            {
                _f.Boss.TakeDamage(full * WindowHit);
            }

            Assert.IsTrue(_f.Signature.Window.IsBroken, "the window did not break");
            yield return RoundP2Field.Until(() => _f.Intro.Barks > 0, "the meeting's bark");
            int barks = _f.Intro.Barks;
            // TEST FIX (ruling 187): wrecked after the meeting's bark, Spencer sent away first; so the spot at 33 is in reach and
            // only the broken window can call the burrow off.
            WreckGateOneWithSpencerAway();
            yield return WaitGameSeconds(BarkCooldown + 1f);
            int from = Frames.Count;
            yield return _f.ToTheFirstBurrow();
            yield return _f.UntilState("Roar");
            yield return _f.UntilState("Road");
            yield return WaitGameSeconds(2f);
            Assert.AreEqual(1, _f.Brain.Record.Burrows, "the burrow did not come due");
            Assert.AreEqual(0, _f.Brain.Record.WentUnder, "counted as a dive");
            AssertSpencerUp("Spencer is down: his silence proves nothing");
            Assert.AreEqual(barks, _f.Intro.Barks, "Spencer said something");
            Assert.AreEqual(1, _f.Announced.Count, "a trip was announced");
            Assert.AreEqual(1, _f.Director.Scenes.Asked, "a scene for a burrow that never happened");
            for (int i = from; i < Frames.Count; i++)
            {
                Assert.IsFalse(Frames[i].Hidden, $"frame {i}: it hid");
            }
        }

        // Catches a boss that walks past the guns beside its road (D3: gun damage 0) or strikes without its rest.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator OnItsRoad_HeStopsAndStrikesAGunTwice()
        {
            yield return _f.Load();
            yield return ThroughTheEntrance();
            KillTheEscort();
            yield return _f.ToSpeed(1f);
            Tower gun = _f.PlantGun(19f);
            EnemyDefinition gravemaw = RoundP2Field.GravemawDefinition;
            float multiplier = (float)RoundP2Field.Get(_f.Boss, "_structureDamageMultiplier");
            var blows = new List<float>();
            var braces = new List<float>();
            var moves = new List<float>();
            float before = gun.Health.Current;
            int others = 0;
            _f.Boss.GunStruck += s =>
            {
                others += s == (object)gun ? 0 : 1;
                blows.Add(Time.time);
            };
            _f.Boss.Braced += (at, seconds) => braces.Add(Time.time);
            Vector3 last = _f.Boss.transform.position;
            yield return _f.SkippingLinesUntil(() =>
            {
                Vector3 now = _f.Boss.transform.position;
                if (blows.Count >= 2 && (now - last).sqrMagnitude > 1e-8f)
                {
                    moves.Add(Time.time);
                }

                last = now;
                return moves.Count > 0 && Time.time >= moves[0] + WalkAfterStop + 0.5f;
            }, "two blows and the walk after them");
            Assert.AreEqual(0, others, "another structure was struck");
            Assert.AreEqual(2, blows.Count, "two blows a stop: " + string.Join(", ", blows));
            Assert.AreEqual(gravemaw.GunStrikeInterval, blows[1] - blows[0], FrameSlack, "the second an interval later");
            // TEST FIX (round MNT1, ruling 268): since round FB1 a difficulty also has its own factor on what guns take.
            Assert.AreEqual(2f * gravemaw.GunDamage * multiplier * _f.Context.Difficulty.TowerDamageFactor, before - gun.Health.Current, 1e-2f, "two blows of 45 times Medium's multipliers");
            Assert.AreEqual(gravemaw.StopSeconds, moves[0] - braces[0], 2f * FrameSlack, "it stands for the whole stop");
            Assert.IsFalse(braces.Exists(b => b > moves[0] && b < moves[0] + WalkAfterStop), "it braced again within its rest");
            Assert.IsTrue(gun.IsAlive);
        }

    }
}
