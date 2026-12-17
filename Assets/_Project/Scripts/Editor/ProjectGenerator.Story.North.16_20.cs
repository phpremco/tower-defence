using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// The dialogues of Northern Crown's levels 16 to 20 (draft C3-P4, STORY_C3_16_20.md), with an air warning two waves
    /// before each level's first flyers. Which moment starts each one is in <see cref="LevelSpecs.NorthStory"/>.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateNorthDialogues16To20(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue("Dlg_C3_16_Start",
                Say(ora, "Three basins, stepped. Ice in all three: softening. Two roads to our doors."),
                Say(mercer, "Locks. Somebody built locks up here."),
                Say(voss, "Or something grew them. Either way, the water wants to go downhill, and so do they."));

            CreateDialogue("Dlg_C3_16_Glaze",
                Say(voss, "Glazebacks on the road, Spencer. Remember: cold first, then heat. A Cryo to chill them, then a Lava Ball over the top."),
                Say(mercer, "Freeze it, then cook it. My grandmother did that to every pan she owned."),
                Say(voss, "And every pan cracked. That is the idea."));

            CreateDialogue("Dlg_C3_16_Air",
                Say(ora, "Skyrays over the upper basin. Arrival: two waves."),
                Say(mercer, "Rockets or Flak by the doors, please. They stop at the gates like everything else."));

            CreateDialogue("Dlg_C3_16_Drain",
                Say(ora, "Middle basin: water level falling fast. The bed will carry traffic next wave."),
                Say(mercer, "A brand new road, straight to the door. Who ordered that?"),
                Say(voss, "Nobody. The thaw did. Put something at the lower lock before it is dry."));

            CreateDialogue("Dlg_C3_17_Start",
                Say(ora, "Solar elevation: below the horizon for nineteen days. Three roads. Only the road surface is lit."),
                Say(mercer, "So I shoot at whatever the lamps show me. And the thing on the hill?"),
                Say(ora, "Stationary. Watching."));

            CreateDialogue("Dlg_C3_17_Air",
                Say(ora, "Skyrays in the dark, high up. Two waves."),
                Say(mercer, "I can't see them, and they can see the lamps. Rockets by the gates, Flak where the roads meet."));

            CreateDialogue("Dlg_C3_17_Dark",
                Say(ora, "Snowfall. Visibility on the roads: falling to nothing. Four waves."),
                Say(voss, "The guns still see heat, Spencer. You will not. Trust them."),
                Say(mercer, "Four waves of trusting a machine. Fine. Keep the coffee hot."));

            CreateDialogue("Dlg_C3_18_Start",
                Say(ora, "Terraces, eleven steps. Our base: top step. Two landings below are hollow."),
                Say(mercer, "High ground. Finally something on our side."),
                Say(voss, "Guns on a terrace reach further. Just do not build on the hollow ones, they will not stay landings."));

            CreateDialogue("Dlg_C3_18_Air",
                Say(ora, "Frostbat flock rising from the ridge. Arrival: two waves."),
                Say(mercer, "Bats. Flak on the top step, where it covers two roads. Rockets near the doors."));

            CreateDialogue("Dlg_C3_18_Lake",
                Say(ora, "Ridge reached. The great lake is in sight. Surface: frozen. Depth under the ice: unknown."),
                Say(mercer, "It's flat, it's white, it's enormous. Why does it feel like it's looking back?"),
                Say(voss, "Because every track on this continent ends there. Hold the stair first. Then we look."));

            CreateDialogue("Dlg_C3_19_Start",
                Say(ora, "Three stone gates. Older than the crystal veins. Our base sits between them."),
                Say(mercer, "Somebody built gates out here to keep something out. Or in."),
                Say(voss, "The carvings face the lake. Whoever made them was afraid of the water, not of us."));

            CreateDialogue("Dlg_C3_19_Air",
                Say(ora, "Skyrays circling the north gate. Two waves."),
                Say(mercer, "Anti-air in the middle then, where all three doors meet. Rockets and Flak."));

            CreateDialogue("Dlg_C3_19_Still",
                Say(ora, "Contact at the lake. Mass: very large. Movement: none."),
                Say(mercer, "Large and not moving. That's the worst kind."),
                Say(voss, "It is not attacking. It is waiting. Hold these gates, Spencer, and we go and ask it why."));

            CreateDialogue("Dlg_C3_20_Start",
                Say(ora, "Lake perimeter reached. One contact, under the ice, at the centre. Heartbeat: very slow."),
                Say(voss, "Everything on this continent walked away from that lake, Spencer. Not towards it. Away."),
                Say(mercer, "Then we hold the shore and let it sleep. That's a plan I like."));

            CreateDialogue("Dlg_C3_20_Air",
                Say(ora, "Skyrays over the shore. Two waves."),
                Say(mercer, "Rockets by the doors. If those birds stop at a gate, I want something waiting."));

            CreateDialogue("Dlg_C3_20_Stir",
                Say(ora, "The contact is moving. Ice stress along the shore road: rising."),
                Say(voss, "He is waking up, Spencer. When he comes up, the shore road opens with him."),
                Say(mercer, "So I get a giant and a new road at once. Guns on the shore, now."));

            CreateDialogue("Dlg_C3_20_Rise",
                Say(ora, "Surface breach. The contact is on the shore road."),
                Say(mercer, "There he is. Every gun on him. Drive him back under the ice!"));

            CreateDialogue("Dlg_C3_20_Return",
                Say(ora, "The lake is breaking. Single contact, rising. Ice on the guns near the shore."),
                Say(mercer, "He's back, and he's freezing my guns. Lava on the armour, keep him off the doors."));

            CreateDialogue("Dlg_C3_20_Down",
                Say(mercer, "He's down. He's... kneeling?"),
                Say(ora, "Contact stationary. Heartbeat: stopped. Hostile movement: none."));

            // Script (Docs/STORY.md, level 20, end), translated.
            CreateDialogue("Dlg_C3_20_Won",
                Say(voss, "He did not fight to win, Spencer. He stood in front of something. As if he was guarding it."),
                Say(mercer, "A Warden. A guard. But of what?"));
        }
    }
}
