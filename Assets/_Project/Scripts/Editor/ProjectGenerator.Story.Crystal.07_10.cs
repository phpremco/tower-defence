using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// Dialogues of Crystal Plains levels 7 to 10 (S5; Tools/PlayTest/S5_spec.md, section 2). Lines marked "proposed" are
    /// not in the script (Docs/STORY.md) and wait for Remco's approval. Which moment starts each one is in the level
    /// specs (LevelSpecs.Crystal.07_10.cs).
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateCrystalDialogues07To10(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            // Proposed.
            CreateDialogue("Dlg_L07_Start",
                Say(ora, "Fast contacts on every scan. The canyon funnels them."),
                Say(mercer, "Then we slow the funnel."));

            // Proposed.
            CreateDialogue("Dlg_L08_Start",
                Say(voss, "I'm close to something, Spencer. The crystals can power more than lights. Hold this one for me."));

            // From the script.
            CreateDialogue("Dlg_L09_Start",
                Say(ora, "Tesla online. Power source: Crysium. Consumption: zero."));

            // Proposed.
            CreateDialogue("Dlg_L10_Start",
                Say(ora, "Contact count exceeds all previous engagements."),
                Say(mercer, "Good thing I sharpened the blade."));
        }
    }
}
