using System.Collections.Generic;
using System.Text;
using Game.Combat;
using Game.Core;
using Game.Levels;
using Game.PathObjects;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C2-F4 in data, for a project the full generator is never run on: the Decoy Beacon (plan C2, row C2-F4), the
    /// look of its call and of its end (Vfx_DecoyPulse, Vfx_DecoyBreak) and the line ORA and Spencer have for the first
    /// one set down. Each piece is a method the full generator's own step calls too, so both write the same. Safe to run
    /// again: a second run changes nothing. No level sells or rewards the beacon yet: it becomes the reward of C2_12 and
    /// debuts on C2_13 with batch C2-L3 (<see cref="LevelSpecs.AshenDecoyId"/>).
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string DecoyPulseVfx = "DecoyPulse";
        private const string DecoyBreakVfx = "DecoyBreak";

        // First values (C2-F4). A pack that reaches it bites about 50 a second (six Siftjaws at 9 every 1.1 s, eight
        // Prowlers at 7 a second), so 300 holds a pack six seconds under the guns and brings its diggers up for all of
        // them; a few stragglers never eat it, so it leaves by itself after 20 s. It calls 2.6 cells far: across a wide
        // road from the pad beside it and two cells up and down it. One stands at a time and the next is ready 30 s
        // after the last was set down, so beacons cannot be chained into a gate that never falls. At 60 it costs more
        // than a Chrono Field (45) and a Barrel (50) and less than a Lava Ball (70).
        public const int DecoyCost = 60;
        public const float DecoyRadius = 2.6f;
        public const float DecoyBiteDistance = 0.8f;
        public const float DecoyHealth = 300f;
        public const float DecoySeconds = 20f;
        public const int DecoyAtOnce = 1;
        public const float DecoyCooldown = 30f;
        private const float DecoyPulseSeconds = 1.6f;

        // The lamp's yellow: a warning light of ours (cool hull, yellow lamp), nothing like the aliens' orange.
        private static readonly Color DecoyLamp = new Color(1f, 0.88f, 0.35f);

        private const string DecoyTip = "A Decoy Beacon calls walkers off the road to bite it, and a Siftjaw has to come up to do it. Set it where your guns overlap. Bosses and flyers ignore it.";

        private static PathObjectDefinition CreateDecoyBeacon()
        {
            PathObjectDefinition decoy = CreatePathObject(LevelSpecs.AshenDecoyId, "Decoy Beacon", PathObjectKind.Decoy, PathObjectPlacement.Beside, TargetLayers.Ground, DecoyCost, DecoyRadius, DecoyBiteDistance, 0f, 1f, 0f, DecoySeconds, DecoyLamp, PathObjectEffect.Lure,
                "Stands beside the road and calls every walker near it. They leave the road to bite it instead of your gates, and a digger has to come up to do it. Bosses and flyers ignore it. One at a time.");
            var so = new SerializedObject(decoy);
            so.FindProperty("_health").floatValue = DecoyHealth;
            so.FindProperty("_pulseSeconds").floatValue = DecoyPulseSeconds;
            so.FindProperty("_maxActive").intValue = DecoyAtOnce;
            so.FindProperty("_cooldown").floatValue = DecoyCooldown;
            // By value: the look enum has a gap (6 was never used), so an index is not a value there.
            so.FindProperty("_look").intValue = (int)PathObjectLook.Beacon;
            so.FindProperty("_pulseVfx").objectReferenceValue = Vfx(DecoyPulseVfx);
            so.FindProperty("_impactVfx").objectReferenceValue = Vfx(DecoyBreakVfx);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(decoy);
            return decoy;
        }

        // The two looks of the beacon, written from the same specs the full Vfx step reads.
        private static void WriteDecoyVfx()
        {
            foreach (VfxSpec spec in VfxSpecs)
            {
                if (spec.Name == DecoyPulseVfx || spec.Name == DecoyBreakVfx)
                {
                    WriteImpact(LoadOrCreate<ImpactVfxDefinition>(VfxPath(spec.Name)), spec, new Dictionary<string, VfxSheet>());
                }
            }
        }

        /// <summary>
        /// The beacon's two lines, written ahead of its level as the Cryo's were (C2_13; <see cref="LevelSpecs.AshenStory"/>
        /// holds their rows, batch C2-L3 imports the level): the opening with Voss's script line ("This beacon lures them
        /// up", plan C2) and the line for the first beacon set down. Everything but Voss's sentence is a proposal.
        /// </summary>
        private static void CreateAshenDecoyLines(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue(LevelSpecs.AshenDecoyDebutDialogue,
                Say(voss, "Siftjaw packs under the dunes. This beacon lures them up. Set it down where your guns overlap."),
                Say(mercer, "Bait. Finally something they'd rather chew on than my gates."));
            CreateDialogue(LevelSpecs.AshenDecoyFirstUseDialogue,
                Say(ora, "Decoy Beacon live. Walkers in range are leaving the road for it. Diggers are surfacing."),
                Say(mercer, "Chew on that. Guns, they're all yours."));
            WriteLoadingTip(LevelSpecs.AshenDecoyFirstUseDialogue, DecoyTip);
        }

        public static string ApplyRoundC2F4()
        {
            var report = new StringBuilder();
            WriteDecoyVfx();
            PathObjectDefinition decoy = CreateDecoyBeacon();
            report.Append(System.FormattableString.Invariant(
                $"{decoy.name}: cost {decoy.Cost}, calls {decoy.Radius:0.#} cells, bitten from {decoy.TriggerRadius:0.#}, health {decoy.Health:0}, {decoy.Lifetime:0} s, {decoy.MaxActive} at once, next after {decoy.Cooldown:0} s, problem '{decoy.DecoyProblem()}'\n"));
            report.Append($"{decoy.name}: look {decoy.Look}, call {(decoy.PulseVfx != null ? decoy.PulseVfx.name : "MISSING")}, end {(decoy.ImpactVfx != null ? decoy.ImpactVfx.name : "MISSING")}\n");

            // Its model: the one colony export of its look, synced and built alone (every other export is left as it is).
            int wearing = BlenderColonyBuilder.RebuildGadget(PathObjectLook.Beacon);
            report.Append($"{decoy.name}: model {(decoy.Art != null ? decoy.Art.name : "MISSING")}, worn by {wearing}\n");

            CreateAshenDecoyLines(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            report.Append($"dialogues: {LevelSpecs.AshenDecoyDebutDialogue}, {LevelSpecs.AshenDecoyFirstUseDialogue}\n");

            AssetDatabase.SaveAssets();
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int keyed))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }
    }
}
