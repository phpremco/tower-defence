using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C3-F7 in data, for a project the full generator is never run on: the Glazeback, a Shardback sealed in clear ice
    /// that Thermal Shock (cold, then fire) breaks for good. No level lists it; its first level is Northern Crown's 15, which
    /// carries its scan too. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string GlazebackId = "Glazeback";

        // First values: half as tough again as a Shardback and a little slower, and a third of every hit while the ice holds,
        // so a defence without cold and fire brings it down late instead of never.
        private const float GlazebackOverShardback = 1.5f;
        private const float GlazebackSpeed = 0.68f;
        private const float GlazebackVoicePitch = 1.15f;
        public static readonly SealSpec GlazebackSeal = new SealSpec { DamageShare = 0.35f, ChillFactor = 2f };

        private static readonly Color GlazeHide = new Color(0.78f, 0.92f, 1f);

        private static EnemyDefinition CreateGlazeback() => CreateEnemy(new Creature
        {
            Id = GlazebackId,
            Description = "Shardback sealed in clear ice, smooth as a lens. Rail slugs slide off and fire alone only wets it. Cold and sudden heat together crack the ice for good. After that it is a Shardback like any other.",
            Layer = TargetLayers.Ground, Speed = GlazebackSpeed, BaseDamage = 5, Element = Element.Ice,
            Health = BalanceSheet.BodyOf(ShardbackToughness * GlazebackOverShardback), Armor = BalanceSheet.ArmourOf(ShardbackToughness * GlazebackOverShardback),
            Attack = AttackStyle.Sting, AttackDamage = 4f, BlockadeDamage = 16f, AttackRange = 2.6f, AttackInterval = 1.9f,
            Color = GlazeHide, Eyes = new Color(0.85f, 1f, 1f), Accent = new Color(0.9f, 1f, 1f), Blood = RimeBlood,
            Scale = 0.88f, Shape = EnemyShape.Shardback, Death = DeathStyle.Shatter,
            Seal = GlazebackSeal,
        });

        private static void WriteSeal(SerializedProperty seal, SealSpec spec)
        {
            seal.FindPropertyRelative("DamageShare").floatValue = spec.DamageShare;
            seal.FindPropertyRelative("ChillFactor").floatValue = spec.ChillFactor;
        }

        [MenuItem("Tools/Generate/C3-F7 Glazeback")]
        public static void ApplyRoundC3F7Menu() => Debug.Log(ApplyRoundC3F7());

        /// <summary>The creature with its art, voice, family and Codex entry, and the keys of its texts; nothing else is touched.</summary>
        public static string ApplyRoundC3F7()
        {
            var report = new StringBuilder();
            report.Append($"creatures that wear the rebuilt art {BlenderArtBuilder.RebuildOnly(GlazebackId)}\n");
            EnemyDefinition glazeback = CreateGlazeback();
            WearArt(glazeback);
            report.Append($"voices listed: {ListVoices(new List<CreatureVoice> { CreateVoice(VoiceOf(GlazebackId)) })}\n");
            AddToCodex(new List<EnemyDefinition> { glazeback });
            ApplyCreatureFamilies();
            report.Append(System.FormattableString.Invariant(
                $"{glazeback.name}: body {glazeback.MaxHealth:0}, armour {glazeback.Armor:0}, speed {glazeback.Speed:0.##}, reward {glazeback.Reward}, family {glazeback.Family}, ice lets {glazeback.Seal.DamageShare:0.##} through, chill x{glazeback.Seal.ChillFactor:0.#}, art {(glazeback.Art != null ? glazeback.Art.name : "NONE")}\n"));
            AssetDatabase.SaveAssets();
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int _))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }
    }
}
