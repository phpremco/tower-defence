using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// Dialogues of Crystal Plains levels 18 to 20 (S5 M6; Tools/PlayTest/S5_dialogue_proposals.md). Lines marked
    /// "script" are Remco's (Docs/STORY.md); every other line is a proposal and the current text until he edits it.
    /// Which moment starts each one is in the level specs (LevelSpecs.Crystal.18_20.cs). Left out of the proposals:
    /// Dlg_L19_Quake (specs v2: the tremors are Drillhead Prime's), Dlg_L20_Boss (the Gravemaw's intro plays at that
    /// moment), the lava-lore line in Dlg_L18_Ball (Remco, 2026-11-28: no explanation) and, in Dlg_L20_Cameo, "It took
    /// our fire" (the cameo's body is shown, not shot at). Remco keeps ORA's "Not zero." in Dlg_L20_Down.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateCrystalDialogues18To20(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            // Script, with Spencer's line appended.
            CreateDialogue("Dlg_L18_Start",
                Say(voss, "If they use lava, so do we."),
                Say(mercer, "Bowling. You built me bowling."));

            CreateDialogue("Dlg_L18_Ball",
                Say(ora, "Lava Ball released. It rolls to the base and burns what it touches."),
                Say(voss, "One ball through a full file pays for itself. Wait until they line up."));

            CreateDialogue("Dlg_L18_Rollers",
                Say(ora, "Twelve fast contacts out of the north channel. Rolling."),
                Say(mercer, "Downhill. Naturally."));

            CreateDialogue("Dlg_L18_Won",
                Say(voss, "Stone, sand, water, wood, fire. Every element has its own kind."),
                Say(mercer, "And all of them angry at the same people."),
                Say(voss, "Yes. That's the part I can't explain."));

            // Script.
            CreateDialogue("Dlg_L19_Start",
                Say(ora, "R.A.T. ready for drop."),
                Say(mercer, "Finally some help on the ground."));

            CreateDialogue("Dlg_L19_Rat",
                Say(ora, "R.A.T. on the road. It paces their leaders, then holds at the base."),
                Say(mercer, "Good dog."));

            CreateDialogue("Dlg_L19_Span",
                Say(ora, "Structural warning: north span."),
                Say(voss, "It won't take many more crossings. When it falls, all of it comes south."));

            CreateDialogue("Dlg_L19_SpanFalls",
                Say(ora, "North span down. All contacts rerouting south."),
                Say(mercer, "Move the guns. R.A.T., you're up."));

            CreateDialogue("Dlg_L19_Boss",
                Say(ora, "Large contact. Its pulses shake the field. It breeds as it walks."),
                Say(mercer, "A queen. So who was everyone else working for?"));

            CreateDialogue("Dlg_L19_Won",
                Say(mercer, "Everything they have, and the line held."),
                Say(ora, "One site remains on this continent: the main drill."),
                Say(voss, "Every tremor we logged is centred under it, Spencer."));

            CreateDialogue("Dlg_L20_Start",
                Say(ora, "Main drill at full depth. Yield: highest on record."),
                Say(voss, "And every tremor points here. Build near the cracks, Spencer. Keep a second line."),
                Say(mercer, "You think it comes up inside the wire."),
                Say(voss, "I think it comes up wherever it wants."));

            // The spec's line, with two appended.
            CreateDialogue("Dlg_L20_Tremor",
                Say(ora, "Seismic activity under the main drill."),
                Say(mercer, "ORA, tell me that's the drill."),
                Say(ora, "It is not the drill."));

            CreateDialogue("Dlg_L20_Quake2",
                Say(ora, "Seismic activity rising. The rig's footing is failing."),
                Say(voss, "It's circling the drill."));

            CreateDialogue("Dlg_L20_Cameo",
                Say(mercer, "What was THAT?!"),
                Say(ora, "Subterranean contact. Scale: exceeds all records."),
                Say(voss, "It wasn't attacking. It was looking."));

            CreateDialogue("Dlg_L20_Down",
                Say(mercer, "It's down. Tell me it's down."),
                Say(ora, "Contact terminated. Seismic activity: falling. Not zero."),
                Say(voss, "It came from far below our deepest scan. Nothing that size lives alone down there."));

            // Script.
            CreateDialogue("Dlg_L20_Won",
                Say(ora, "Crystal Plains secured. Extraction at full capacity."),
                Say(mercer, "Five more continents, Doc."),
                Say(voss, "I know. And they are different there."));
        }
    }
}
