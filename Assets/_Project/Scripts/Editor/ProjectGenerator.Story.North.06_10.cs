using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// The dialogues of Northern Crown's levels 6 to 10 (batch C3-L2): the script's lines (Docs/STORY.md, continent 3) kept
    /// word for word, and round C3ART's proposals in the same voices. Which moment starts each one is in
    /// <see cref="LevelSpecs.NorthStory"/>.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateNorthDialogues06To10(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer, SpeakerDefinition nti)
        {
            CreateDialogue("Dlg_C3_06_Start",
                Say(ora, "Stacked stone, three sites. Not erosion. Someone placed them."),
                Say(mercer, "Then someone has a good view. Those stones are the only high ground here, so they're mine."));

            CreateDialogue("Dlg_C3_06_Air",
                Say(ora, "Skyrays over the standing stones, heading our way."),
                Say(mercer, "The stones won't stop them. Coins aside for a Flak Turret by the base."));

            CreateDialogue(LevelSpecs.NorthWeaverDialogue,
                Say(ora, "Pack damage is being undone. Cause: the one with the spindle."),
                Say(mercer, "I shoot a hole in one and they all sew it shut?"),
                Say(voss, "It spins threads that mend whatever walks beside it, and it mends itself from them. Every gun on the weaver, Spencer. The rest can wait."));

            CreateDialogue("Dlg_C3_06_Boss",
                Say(ora, "Large contact. A Shardback, several times over. It breaks lake ice with its head."),
                Say(mercer, "A gate is thinner than lake ice. Railguns, please."));

            CreateDialogue("Dlg_C3_07_Start",
                Say(ora, "One road. It crosses the crevasse three times. Depth of the crevasse: no reading."),
                Say(mercer, "Nobody look down. Guns at the crossings, and watch the walls: something is digging in there."));

            CreateDialogue("Dlg_C3_07_Air",
                Say(ora, "Air contacts over the crevasse. The bridges mean nothing to them."),
                Say(voss, "Skyrays fly straight across, Spencer. The Railgun and the Shatter can't aim up. A Flak Turret can."));

            CreateDialogue("Dlg_C3_07_Mend",
                Say(mercer, "More of those weavers, and they walk close together now. I kill one, two others put it back."),
                Say(voss, "Then one shot at a time will never do. Hold on, I'm mixing something."));

            CreateDialogue("Dlg_C3_07_Won",
                Say(voss, "Put an Acid Sprayer beside a Cannon. The shell carries the acid and spreads it over the whole group."),
                Say(mercer, "A cannon that spits. Doc, you scare me sometimes."));

            CreateDialogue("Dlg_C3_08_Start",
                Say(voss, "This is where they spin. One weaver alone is slow and soft. A group heals faster than you can shoot, so break the group first."),
                Say(mercer, "Acid on all of them, then the one with the spindle. Got it."));

            CreateDialogue("Dlg_C3_08_Air",
                Say(ora, "Skyrays circling the hollow. They will dive on the middle."),
                Say(mercer, "Base in the middle, so flak in the middle. I'm saving for a Flak Turret."));

            CreateDialogue("Dlg_C3_08_Boss",
                Say(ora, "Large contact. Three spindles. Every thread in the hollow runs to it."),
                Say(mercer, "So that's whose living room this is."));

            CreateDialogue("Dlg_C3_08_Won",
                Say(voss, "I followed the threads, Spencer. They go into the ground. I stopped at forty metres. They didn't."),
                Say(mercer, "Then let's stay up here, Doc."));

            CreateDialogue("Dlg_C3_09_Start",
                Say(ora, "Crystal veins under all three roads. They are warm."),
                Say(mercer, "Warm ground in this cold. No wonder they like it here."));

            CreateDialogue("Dlg_C3_09_Air",
                Say(ora, "Flyers rising out of the pit. They don't need a road."),
                Say(voss, "Keep coins for a Flak Turret, Spencer. The veins can wait. The Skyrays won't."));

            CreateDialogue("Dlg_C3_09_Veins",
                Say(voss, "Look at the map. The crystal veins don't run at random. They all point the same way. Down."),
                Say(mercer, "I was hoping for a direction I can walk away from."));

            CreateDialogue("Dlg_C3_10_Start",
                Say(ora, "Relay Nine. Company mast, not on our map. Damage: from below."),
                Say(mercer, "Not on our map. Someone back home should buy a new map."));

            CreateDialogue("Dlg_C3_10_Air",
                Say(ora, "Air contacts on the mast's radar, closing on the base."),
                Say(mercer, "Good to know the mast still sees something. Flak Turret up before they get here."));

            CreateDialogue("Dlg_C3_10_Message",
                Say(nti, 0f, Seg("Results "), new DialogueSegment("REDACTED", SegmentStyle.Redacted), Seg(" confirmed. Do not inform personnel. Protocol "), new DialogueSegment("REDACTED", SegmentStyle.Redacted), Seg(" remains active.")),
                Say(mercer, "ORA, what is this message?"),
                Say(ora, "No access. Continue the defence."));

            CreateDialogue("Dlg_C3_10_Whiteout",
                Say(ora, "Whiteout. Forward scans blind for three waves. Wave preview unavailable."),
                Say(mercer, "Then build for everything."));

            CreateDialogue("Dlg_C3_10_Won",
                Say(voss, "That mast had one good coil left. It's in your blade now. Hit one, and the arc finds two more."),
                Say(mercer, "Thanks, Doc. Did you read that message too?"),
                Say(voss, "I did. And I didn't like how calm it was."));
        }
    }
}
