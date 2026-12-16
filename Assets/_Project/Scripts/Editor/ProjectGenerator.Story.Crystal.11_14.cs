using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// Dialogues of Crystal Plains levels 11 to 14 (S5 M4; Tools/PlayTest/S5_dialogue_proposals.md). Lines marked
    /// "script" are Remco's (Docs/STORY.md); every other line is a proposal and the current text until he edits it.
    /// Which moment starts each one is in the level specs (LevelSpecs.Crystal.11_14.cs). Dlg_L14_Boss of the
    /// proposals is left out: it was written for an Acid Empress, and the level's boss is the Hive Queen since specs v2.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateCrystalDialogues11To14(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue("Dlg_L11_Start",
                Say(ora, "Five gates in series. Each one holds alone."),
                Say(mercer, "Five doors to knock on. Let them try."));

            // Script, with Voss's line appended (the Bulwark's scan).
            CreateDialogue("Dlg_L11_Armour",
                Say(mercer, "My rounds are bouncing off! What is this?"),
                Say(ora, "Analysis: natural armour, formed from stone and crystal."),
                Say(voss, "Shells and mines still crack plate. Upgrade a Cannon and keep it on that one."));

            CreateDialogue("Dlg_L11_Won",
                Say(mercer, "One of those could chew through my gates on its own."),
                Say(ora, "Projection: more will follow."));

            CreateDialogue("Dlg_L12_Start",
                Say(ora, "Armoured contacts on both roads. Count: rising."),
                Say(mercer, "Any answer yet, Doc?"),
                Say(voss, "Not yet. Shells and mines. Buy me time."));

            CreateDialogue("Dlg_L12_Whiteout",
                Say(ora, "Snow squall. Forward scans blind. Wave preview unavailable."),
                Say(mercer, "Then we listen for the heavy ones."));

            CreateDialogue("Dlg_L12_Boss",
                Say(ora, "Large armoured contact. Its plate regrows."),
                Say(mercer, "A king. With a sword. Sure, why not."));

            // Script.
            CreateDialogue("Dlg_L12_Won",
                Say(voss, "They have grown armour. They are learning from us. Give me a moment, I'll find an answer."));

            // Script, with Spencer's line appended.
            CreateDialogue("Dlg_L13_Start",
                Say(voss, "Railgun. A slug at a fraction of light speed. Armour or not, this goes through."),
                Say(mercer, "Point it at the heavy ones. Got it."));

            CreateDialogue("Dlg_L13_Plug",
                Say(ora, "Formation reversed. Armour leads, swarm stacked behind."),
                Say(voss, "Break the plug early, Spencer, or the swarm arrives all at once."));

            CreateDialogue("Dlg_L13_Won",
                Say(mercer, "Straight through. Doc, I could kiss that gun."),
                Say(voss, "Please don't. It's still warm."));

            // Script, with two lines appended (the name "Burrowers" waits for Remco's yes).
            CreateDialogue("Dlg_L14_Between",
                Say(voss, "The AI found the pattern. They live IN the elements. Under the ground, in the rock. That is why our scans saw nothing."),
                Say(mercer, "So they were here all along. Right under the scan."),
                Say(voss, "Burrowers. That's what the lab calls them now."));

            // The Stinger's scan. The third line is the fallback: the sting's range is unchanged (curator, D3).
            CreateDialogue("Dlg_L14_Stinger",
                Say(mercer, "That one's shooting back at my guns!"),
                Say(voss, "Acid tail, armoured plates. It stings every turret it walks past."),
                Say(voss, "The Railgun ignores the plate. And keep a repair drone flying."));

            CreateDialogue("Dlg_L14_Nests",
                Say(ora, "Warning: every nest is opening. Contacts on both sides of all gates."),
                Say(mercer, "Everybody out of the pool. Great."));

            CreateDialogue("Dlg_L14_Won",
                Say(voss, "Your guns took a beating, Spencer. Engineering has a field kit for you."),
                Say(mercer, "A welder. I get a welder."),
                Say(voss, "A very good welder."));
        }
    }
}
