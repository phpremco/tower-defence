using System.Collections.Generic;
using System.Linq;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F1, plan row C2-F7a: Ashen Reach's story of levels 1 to 5. The playbook's lesson (Dlg_L19_SpanFalls and
    /// Dlg_L17_Crust never played) is checked twice: every row binds as the import binds it and its moment raises it in
    /// the story selector; and every Ashen level that exists wears exactly its rows, each on a moment the level's own data
    /// has on every difficulty. The levels come in a later round; that check holds for none or for all that exist.
    /// </summary>
    public sealed class AshenStoryTests
    {
        private const string DialogueFolder = "Assets/_Project/Data/Story/Dialogues";
        private const string SpeakerFolder = "Assets/_Project/Data/Story/Speakers";
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const string PathObjectFolder = "Assets/_Project/Data/PathObjects";
        private const string AshenDialoguePrefix = "Dlg_C2_";
        // Batch C2-L3: the company (NTI) speaks in transmissions of its own (the plan: the quota on levels 11 and 12).
        private static readonly string[] Speakers = { "Speaker_Ora", "Speaker_Voss", "Speaker_Mercer", "Speaker_Nti" };

        private static DialogueDefinition Dialogue(string id) => AssetDatabase.LoadAssetAtPath<DialogueDefinition>($"{DialogueFolder}/{id}.asset");

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");

        private static IEnumerable<(string Key, StorySpec Row)> Rows() =>
            LevelSpecs.AshenStoryKeys.SelectMany(key => LevelSpecs.AshenStory(key).Select(row => (key, row)));

        // The trigger the import writes for a row (ProjectGenerator.SpecTriggers), from the assets on disk.
        private static StoryTrigger Bind(StorySpec row)
        {
            var trigger = new StoryTrigger
            {
                Kind = (StoryTriggerKind)System.Enum.Parse(typeof(StoryTriggerKind), row.Kind),
                Wave = row.Wave,
                Dialogue = Dialogue(row.Dialogue),
                Repeat = (StoryRepeat)System.Enum.Parse(typeof(StoryRepeat), row.Repeat),
            };
            if (!string.IsNullOrEmpty(row.Enemy))
            {
                trigger.Enemy = AssetDatabase.FindAssets($"t:EnemyDefinition {row.Enemy}", new[] { EnemyFolder })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                    .FirstOrDefault(enemy => enemy != null && enemy.name == row.Enemy);
            }

            if (!string.IsNullOrEmpty(row.PathObject))
            {
                trigger.PathObject = AssetDatabase.LoadAssetAtPath<Game.PathObjects.PathObjectDefinition>($"{PathObjectFolder}/{row.PathObject}.asset");
            }

            return trigger;
        }

        // The event the story listener raises at the trigger's moment (LevelStoryListener).
        private static StoryEvent MomentOf(StoryTrigger trigger)
        {
            switch (trigger.Kind)
            {
                case StoryTriggerKind.LevelStart: return StoryEvent.LevelStart();
                case StoryTriggerKind.WaveStart: return StoryEvent.WaveStart(trigger.Wave);
                case StoryTriggerKind.FirstSighting: return StoryEvent.FirstSighting(trigger.Enemy);
                case StoryTriggerKind.BossSpawn: return StoryEvent.BossSpawn(trigger.Enemy);
                case StoryTriggerKind.BossDefeated: return StoryEvent.BossDefeated(trigger.Enemy);
                case StoryTriggerKind.LevelWon: return StoryEvent.LevelWon();
                case StoryTriggerKind.FirstUse: return StoryEvent.FirstUse(trigger.PathObject);
                case StoryTriggerKind.BossCameo: return StoryEvent.BossCameo();
                default: return StoryEvent.RouteChanged(trigger.PathIndex);
            }
        }

        [Test]
        public void EveryRow_OfLevelsOneToFive_BindsAsTheImportBindsIt_AndItsMomentPlaysIt()
        {
            var rows = Rows().ToList();
            // Ruling 225: the keys hold levels one to five and any later key a row names (C2-F3: the Cryo's debut, C2_07).
            CollectionAssert.IsSubsetOf(new[] { "C2_01", "C2_02", "C2_03", "C2_04", "C2_05" }, LevelSpecs.AshenStoryKeys);
            CollectionAssert.AllItemsAreUnique(LevelSpecs.AshenStoryKeys);
            CollectionAssert.IsOrdered(LevelSpecs.AshenStoryKeys);
            foreach (string key in LevelSpecs.AshenStoryKeys)
            {
                Assert.IsTrue(rows.Any(r => r.Key == key && r.Row.Kind == "LevelStart"), $"{key} opens with a line");
            }

            foreach ((string key, StorySpec row) in rows)
            {
                StoryTrigger trigger = Bind(row);
                Assert.IsNotNull(trigger.Dialogue, $"{key}: {row.Dialogue} exists (run ProjectGenerator.ApplyRoundC2F1Data)");
                Assert.IsNull(trigger.Problem(), $"{key}: {row.Dialogue} {trigger.Problem()}");
                Assert.AreEqual(StoryRepeat.OncePerSave, trigger.Repeat, $"{key}: {row.Dialogue}");
                var played = new List<DialogueDefinition>();
                int count = StoryTriggerSelector.Select(new[] { trigger }, MomentOf(trigger), id => false, new bool[1], played);
                Assert.AreEqual(1, count, $"{key}: {row.Dialogue} plays at its moment ({trigger.Kind})");
                Assert.AreSame(trigger.Dialogue, played[0]);
            }
        }

        [Test]
        public void EveryAshenDialogue_HasExactlyOneRow_AndSpeaksWithTheTeamsVoices()
        {
            var named = Rows().Select(r => r.Row.Dialogue).ToList();
            CollectionAssert.AllItemsAreUnique(named, "one row per dialogue");
            var speakers = Speakers.Select(s => AssetDatabase.LoadAssetAtPath<SpeakerDefinition>($"{SpeakerFolder}/{s}.asset")).ToList();
            CollectionAssert.AllItemsAreNotNull(speakers);
            var onDisk = AssetDatabase.FindAssets("t:DialogueDefinition", new[] { DialogueFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<DialogueDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(d => d.name.StartsWith(AshenDialoguePrefix, System.StringComparison.Ordinal))
                .ToList();
            CollectionAssert.AreEquivalent(named, onDisk.Select(d => d.name), "no Ashen line without a moment, no moment without its line");
            foreach (DialogueDefinition dialogue in onDisk)
            {
                var errors = new List<string>();
                Assert.IsTrue(dialogue.Validate(errors), $"{dialogue.name}: {string.Join(" ", errors)}");
                Assert.Greater(dialogue.Lines.Count, 0, dialogue.name);
                foreach (DialogueLine line in dialogue.Lines)
                {
                    CollectionAssert.Contains(speakers, line.Speaker, $"{line.Id}: ORA, Voss, Spencer or NTI");
                    Assert.IsTrue(line.Segments.All(s => s.Key.StartsWith("data.dialogue." + dialogue.name, System.StringComparison.Ordinal)), $"{line.Id}: its text is keyed in the table");
                }
            }
        }

        [Test]
        public void EveryImportedAshenLevel_WearsItsRows_AndCanReachEachOnEveryDifficulty()
        {
            int levels = 0;
            foreach (string key in LevelSpecs.AshenStoryKeys)
            {
                LevelDefinition level = Level(key);
                if (level == null)
                {
                    continue;
                }

                levels++;
                StorySpec[] rows = LevelSpecs.AshenStory(key);
                Assert.AreEqual(rows.Length, level.StoryTriggers.Length, $"{key}: its triggers are its rows");
                for (int i = 0; i < rows.Length; i++)
                {
                    StoryTrigger trigger = level.StoryTriggers[i];
                    Assert.IsNotNull(trigger.Dialogue, $"{key}: trigger {i + 1}");
                    Assert.AreEqual(rows[i].Dialogue, trigger.Dialogue.name, $"{key}: trigger {i + 1}");
                    Assert.IsNull(Unreachable(level, trigger), $"{key}: {trigger.Dialogue.name} {Unreachable(level, trigger)}");
                }
            }

            // Ruling 225: a key whose level has no spec yet (C2_07) is not counted.
            int specced = LevelSpecs.AshenStoryKeys.Count(k => LevelSpecs.All.Any(s => s.Key == k));
            Assert.That(levels, Is.EqualTo(0).Or.EqualTo(specced), "none imported yet, or every key with a spec");
        }

        // The reach check on a Crystal Plains level whose lines are known to play (Molten Stair: its start, a gadget's first
        // use, a wave line and the win); and on made-up lines it must refuse: a wave past the end, a gadget it does not sell.
        [Test]
        public void TheReachCheck_PassesLinesThatPlay_AndRefusesLinesThatCannot()
        {
            LevelDefinition stair = Level("C1_18");
            Assert.IsNotNull(stair);
            Assert.AreEqual(4, stair.StoryTriggers.Length);
            foreach (StoryTrigger trigger in stair.StoryTriggers)
            {
                Assert.IsNull(Unreachable(stair, trigger), $"{trigger.Dialogue.name} {Unreachable(stair, trigger)}");
            }

            StoryTrigger ball = stair.StoryTriggers.Single(t => t.Kind == StoryTriggerKind.FirstUse);
            LevelDefinition landing = Level("C1_01");
            Assert.IsFalse(landing.PathObjects.Contains(ball.PathObject), "the first level sells no Lava Ball");
            Assert.IsNotNull(Unreachable(landing, ball));
            var late = new StoryTrigger { Kind = StoryTriggerKind.WaveStart, Wave = 999, Dialogue = stair.StoryTriggers[0].Dialogue };
            Assert.IsNotNull(Unreachable(stair, late));
        }

        /// <summary>Null when the level's data has the trigger's moment on every difficulty, otherwise why it never plays.</summary>
        private static string Unreachable(LevelDefinition level, StoryTrigger trigger)
        {
            if (level.DifficultyWaves.Length == 0)
            {
                return "has no waves.";
            }

            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                string why = UnreachableOn(level, set, trigger);
                if (why != null)
                {
                    return $"on {(set.Difficulty != null ? set.Difficulty.name : "a difficulty")}: {why}";
                }
            }

            return null;
        }

        private static string UnreachableOn(LevelDefinition level, DifficultyWaves set, StoryTrigger trigger)
        {
            WaveDefinition[] waves = set.Waves ?? new WaveDefinition[0];
            IEnumerable<EnemyDefinition> spawned = waves.Where(w => w != null).SelectMany(w => w.Groups).Select(g => g.Enemy).Where(e => e != null);
            switch (trigger.Kind)
            {
                case StoryTriggerKind.WaveStart:
                    return trigger.Wave >= 1 && trigger.Wave <= waves.Length ? null : $"wave {trigger.Wave} of {waves.Length}.";
                case StoryTriggerKind.FirstSighting:
                    return spawned.Contains(trigger.Enemy) ? null : $"no wave brings {trigger.Enemy.name}.";
                case StoryTriggerKind.BossSpawn:
                case StoryTriggerKind.BossDefeated:
                    return spawned.Any(e => e.IsBoss && (trigger.Enemy == null || e == trigger.Enemy)) ? null : "no wave brings its boss.";
                case StoryTriggerKind.FirstUse:
                    return level.PathObjects.Contains(trigger.PathObject) ? null : $"the level does not sell {trigger.PathObject.name}.";
                case StoryTriggerKind.RouteChanged:
                    return level.Routes.Any(r => r.PathIndex == trigger.PathIndex) ? null : $"path {trigger.PathIndex} never opens or closes.";
                case StoryTriggerKind.BossCameo:
                    return level.Events.Any(e => e.Kind == LevelEventKind.BossCameo) ? null : "the level has no boss cameo.";
                default:
                    return null;
            }
        }
    }
}
