using System.Collections.Generic;
using System.Linq;
using Game.Bosses;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round B9b (rulings 196, 205), the raid as plain arithmetic and rules: when a raiding boss dives away (at its
    /// share of the bar it came up with and at nothing else, its seconds up only counted), what it carries to its fight, and what a
    /// level's raid must be (before the last wave, on a ground road, with a last boss to send).
    /// </summary>
    public sealed class RoundB9bRaidTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float Share = 0.2f;
        // Far longer than any raid: with its bar whole it must still be up.
        private const float VeryLong = 100000f;

        private static LevelDefinition Drillhead => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_20.asset");

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        private static LevelDefinition With(LevelDefinition level, int wave, int path)
        {
            LevelDefinition copy = Object.Instantiate(level);
            copy.hideFlags = HideFlags.DontSave;
            var so = new SerializedObject(copy);
            so.FindProperty("_bossRaid.Wave").intValue = wave;
            so.FindProperty("_bossRaid.PathIndex").intValue = path;
            so.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        // Catches a raid that time ends, and a clock that runs while nobody ticks it or does not count what it is given.
        // TEST FIX (ruling 205): no stay ends a raid; its seconds up are only counted.
        [Test]
        public void TheRaid_HasNoStay_ItsSecondsUpAreOnlyCounted()
        {
            var clock = new RaidClock(Share, 1f);
            Assert.IsFalse(clock.IsOver(1f), "over before it began");
            Assert.AreEqual(0f, clock.Up, "it counted before it was ticked");
            clock.Tick(40.5f);
            Assert.AreEqual(40.5f, clock.Up, 1e-4f);
            clock.Tick(VeryLong);
            Assert.IsFalse(clock.IsOver(1f), "time ended the raid");
            Assert.IsFalse(clock.IsOver(0.81f), "time and a part of its share ended the raid");
            Assert.IsTrue(clock.IsOver(0.8f), "its share is gone");
        }

        // Catches a share taken of a full bar instead of the bar it came up with, and a bar that rose counted as loss.
        // TEST FIX (ruling 205): the share is of the bar it started the raid with (0.2 of 0.9 is 0.18 of a full bar).
        [Test]
        public void TheRaid_IsOverOnceItsShareOfTheBarItCameWithIsGone()
        {
            var clock = new RaidClock(Share, 0.9f);
            clock.Tick(5f);
            Assert.IsFalse(clock.IsOver(0.73f), "0.17 of a full bar lost is not yet a fifth of 0.9");
            Assert.AreEqual(0.17f, clock.Lost(0.73f), 1e-4f);
            Assert.IsTrue(clock.IsOver(0.72f), "a fifth of the bar it came with is lost");
            Assert.IsTrue(clock.IsOver(0.5f));
            Assert.AreEqual(0f, clock.Lost(0.95f), "a bar above where it came up is no loss");
            Assert.IsFalse(clock.IsOver(0.95f));
        }

        // Catches a fight that starts with a full bar after a raid, numbers mixed up between bosses, and a negative carry.
        [Test]
        public void WhatItLeftWith_IsCarriedToTheUnit_PerBoss()
        {
            var carry = new BossCarry();
            EnemyDefinition gravemaw = Gravemaw;
            Assert.IsFalse(carry.TryGet(gravemaw, out _, out _), "a carry before any raid");
            carry.Leave(gravemaw, 66906.25f, 1234.5f);
            Assert.IsTrue(carry.TryGet(gravemaw, out float body, out float armour));
            Assert.AreEqual(66906.25f, body);
            Assert.AreEqual(1234.5f, armour);
            var other = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Skitter.asset");
            Assert.IsNotNull(other);
            Assert.IsFalse(carry.TryGet(other, out _, out _), "another creature's carry");
            Assert.IsFalse(carry.TryGet(null, out _, out _));
            carry.Leave(gravemaw, -5f, -1f);
            Assert.IsTrue(carry.TryGet(gravemaw, out body, out armour));
            Assert.AreEqual(0f, body);
            Assert.AreEqual(0f, armour);
        }

        // Catches a raid on the last wave or beyond it, on a flying route or a path the level does not have.
        [Test]
        public void ARaid_LiesBeforeTheLastWave_OnAGroundRoad()
        {
            EnemyPath[] paths = Drillhead.Paths.ToArray();
            int flying = System.Array.FindIndex(paths, path => path.Flying);
            Assert.GreaterOrEqual(flying, 0, "level 20 has no flying route: this proves nothing");
            Assert.IsNull(new BossRaidSpot(0, 99).Problem(60, paths), "no raid, no problem");
            Assert.IsFalse(new BossRaidSpot(0, 0).Exists);
            Assert.IsNull(new BossRaidSpot(30, 0).Problem(60, paths));
            Assert.IsNull(new BossRaidSpot(59, 0).Problem(60, paths));
            Assert.IsNotNull(new BossRaidSpot(60, 0).Problem(60, paths), "on the last wave");
            Assert.IsNotNull(new BossRaidSpot(61, 0).Problem(60, paths), "past the last wave");
            Assert.IsNotNull(new BossRaidSpot(30, flying).Problem(60, paths), "on a flying route");
            Assert.IsNotNull(new BossRaidSpot(30, paths.Length).Problem(60, paths), "on a path the level does not have");
            Assert.IsNotNull(new BossRaidSpot(30, 0).Problem(60, null));
        }

        // Catches a raid that sends another boss than the one of the last wave, or one on a level whose last wave has none.
        [Test]
        public void TheRaidsBoss_IsTheContinentBossOfTheLastWave()
        {
            foreach (DifficultyWaves set in Drillhead.DifficultyWaves)
            {
                Assert.AreSame(Gravemaw, BossRaidSpot.FinaleBoss(set.Waves), set.Difficulty.name);
                WaveDefinition[] withoutTheLast = set.Waves.Take(set.Waves.Length - 1).ToArray();
                Assert.AreNotSame(Gravemaw, BossRaidSpot.FinaleBoss(withoutTheLast), "the Gravemaw before the last wave: this proves nothing");
            }

            Assert.IsNull(BossRaidSpot.FinaleBoss(null));
            Assert.IsNull(BossRaidSpot.FinaleBoss(new WaveDefinition[0]));
        }

        // Catches a level validator that lets a broken raid through, or that complains about level 20's own.
        [Test]
        public void TheValidator_NamesABrokenRaid_AndPassesLevel20s()
        {
            LevelDefinition level = Drillhead;
            Assert.IsNull(level.RaidProblem(), "level 20's own raid");
            var errors = new List<string>();
            LevelValidator.Validate(level, errors);
            Assert.IsFalse(errors.Any(error => error.ToLowerInvariant().Contains("raid")), string.Join(" | ", errors));

            int last = level.DifficultyWaves.First().Waves.Length;
            foreach (LevelDefinition broken in new[] { With(level, last, 0), With(level, 30, System.Array.FindIndex(level.Paths.ToArray(), path => path.Flying)) })
            {
                Assert.IsNotNull(broken.RaidProblem());
                errors.Clear();
                Assert.IsFalse(LevelValidator.Validate(broken, errors));
                Assert.IsTrue(errors.Any(error => error.ToLowerInvariant().Contains("raid")), string.Join(" | ", errors));
            }

            Assert.IsNull(With(level, 0, 99).RaidProblem(), "a level without a raid");
        }
    }
}
