using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// Dialogues of Crystal Plains levels 15 to 17 (S5 M5; Tools/PlayTest/S5_dialogue_proposals.md). Lines marked
    /// "script" are Remco's (Docs/STORY.md); every other line is a proposal and the current text until he edits it.
    /// Which moment starts each one is in the level specs (LevelSpecs.Crystal.15_17.cs). Left out of the proposals:
    /// Voss's "same button as your gate repair" (not checked against the ability's slot) and Dlg_L16_Feint (specs v2
    /// replaced the feint by a surge; Dlg_L16_Surge is new here). The pod carries coins only since specs v2.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateCrystalDialogues15To17(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue("Dlg_L15_Start",
                Say(ora, "Field Repair loaded. It mends the gate and every turret within reach of Spencer."),
                Say(mercer, "Gun, blade, welder. I should ask for a raise."));

            CreateDialogue("Dlg_L15_Supply",
                Say(ora, "Supply pod inbound. Coins, at Spencer's post."),
                Say(mercer, "Finally, a surprise I like."));

            // Script, with Voss's line appended (the Lichenhide's scan; no tower named: the sprayer is not owned yet).
            CreateDialogue("Dlg_L15_Regrow",
                Say(mercer, "I just hit that one, and now it's whole again?"),
                Say(ora, "Confirmed. Tissue regrowth while moving."),
                Say(voss, "What leaves your kill zone wounded arrives at the next one whole."));

            CreateDialogue("Dlg_L15_Won",
                Say(voss, "They heal while they walk. So the damage has to walk with them."),
                Say(mercer, "You've got that look again, Doc."));

            // Script, with ORA's line appended.
            CreateDialogue("Dlg_L16_Start",
                Say(voss, "If they keep healing, we make the damage stay. An acid that keeps eating, all the way down the road."),
                Say(ora, "Acid Sprayer online. Coated targets cannot regrow."));

            CreateDialogue("Dlg_L16_Surge",
                Say(ora, "Three waves closing up. No gap between them."),
                Say(voss, "What you leave wounded heals behind the next one. Finish them, Spencer."));

            CreateDialogue("Dlg_L16_Won",
                Say(mercer, "They stopped healing. They looked almost surprised."),
                Say(voss, "So was I."));

            // Script, with ORA's line appended.
            CreateDialogue("Dlg_L17_Between",
                Say(voss, "They even survive in lava. What are these creatures?"),
                Say(ora, "Second road sealed under a lava crust. Crust integrity: falling."));

            CreateDialogue("Dlg_L17_Crust",
                Say(ora, "Crust failure. Second road open."),
                Say(mercer, "There's the other front. Guns are waiting."));

            // The Fire Larva's scan.
            CreateDialogue("Dlg_L17_Larva",
                Say(mercer, "That's not a wave. That's a conveyor belt."),
                Say(voss, "Fire larvae. Small, quick, nose to tail, straight out of the lava."),
                Say(voss, "A Laser Turret keeps up with a file like that. I'd love something that rolls right through it."));

            CreateDialogue("Dlg_L17_Quake",
                Say(ora, "Seismic event. Origin: below sensor depth."),
                Say(mercer, "That wasn't the lava."),
                Say(voss, "No. That was deeper."));
        }
    }
}
