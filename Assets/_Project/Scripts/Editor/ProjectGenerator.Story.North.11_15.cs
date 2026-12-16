using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// The dialogues of Northern Crown's levels 11 to 15 (draft C3-P3, STORY_C3_11_15.md), with an air warning two waves
    /// before each level's first flyers (C3-H4, as levels 6 to 10 have). Which moment starts each one is in
    /// <see cref="LevelSpecs.NorthStory"/>.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateNorthDialogues11To15(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue("Dlg_C3_11_Start",
                Say(ora, "Two roads on one shelf. Between them: a drop. Large flocks ride the updraught."),
                Say(mercer, "So the birds get the view and I get the wind. Flak up front, people."));

            CreateDialogue("Dlg_C3_11_Air",
                Say(ora, "Frostbats over the drop, riding the updraught. Both roads are under them."),
                Say(mercer, "Then both roads get a Flak Turret. Coins aside, people."));

            CreateDialogue("Dlg_C3_11_Flock",
                Say(ora, "Air contacts: too many to count singly. Shardbacks walk in their shadow."),
                Say(mercer, "One shell, one bird. I have more birds than shells, Doc."),
                Say(voss, "They fly wing to wing. A charge could run from one to the next. Give me one evening."));

            CreateDialogue("Dlg_C3_11_Won",
                Say(voss, "Join a Flak Turret and a Tesla Coil. The shell bursts, and the charge runs on through the flock."),
                Say(mercer, "Thunder, on order. Remind me to stay out of the rain."));

            CreateDialogue("Dlg_C3_12_Start",
                Say(ora, "Three roosts on the rim. All asleep. Base at the lowest point."),
                Say(mercer, "We parked in the food bowl. Lovely."),
                Say(voss, "Storm Flak near the base, Spencer. From there it reaches all three, whichever wakes up first."));

            CreateDialogue("Dlg_C3_12_Air",
                Say(ora, "The first roost is stirring. Frostbats, a whole flock of them."),
                Say(voss, "The Railgun and the Shatter cannot aim up, Spencer. A Flak Turret by the base reaches the roost."));

            CreateDialogue("Dlg_C3_12_Roost",
                Say(ora, "Second roost awake. The first has gone quiet."),
                Say(voss, "Watch a Storm Flak burst up there. Every bird that closes up to hide makes the arc longer. It is beautiful, in a horrible way."),
                Say(mercer, "I will take beautiful. There is still one roost asleep up there."));

            CreateDialogue("Dlg_C3_13_Start",
                Say(ora, "Ground temperature: minus thirty. At two metres down: plus ninety. Source: below. Cause: unknown."),
                Say(mercer, "Cold feet and a hot floor. Who lives like this?"),
                Say(voss, "All of them, apparently. Fire walks beside ice here. Bring something for both."));

            CreateDialogue("Dlg_C3_13_Air",
                Say(ora, "Air contacts over the cracks, closing on the base."),
                Say(mercer, "Fire under my feet and birds over my head. Coins aside for a Flak Turret."));

            CreateDialogue("Dlg_C3_13_Split",
                Say(ora, "Tremor. The ground is splitting behind our gate."),
                Say(mercer, "Behind it. Of course. Guns that way, now."));

            CreateDialogue("Dlg_C3_14_Start",
                Say(ora, "Ring of placed stone. Three gaps. Three roads. The base has a door on each."),
                Say(mercer, "Three sides. I only brought two eyes."),
                Say(voss, "Then do not finish one side first. They come door by door now, but that will not last."));

            CreateDialogue("Dlg_C3_14_Air",
                Say(ora, "Skyrays over the ring. They do not care which door is open."),
                Say(voss, "They come in on both sides of the base, Spencer. One Flak Turret will not cover both."));

            CreateDialogue("Dlg_C3_14_Sides",
                Say(ora, "Movement on all three roads. Simultaneous."),
                Say(mercer, "There it is. Anyone who is holding one gun too many on a quiet door: it is not quiet any more."));

            CreateDialogue("Dlg_C3_15_Start",
                Say(ora, "Two roads in use. The south road crosses black ice. Thickness: falling."),
                Say(mercer, "Do I get a warning before I build on that?"),
                Say(ora, "You will hear it."));

            CreateDialogue("Dlg_C3_15_Air",
                Say(ora, "Air contacts over the strait. The ice means nothing to them."),
                Say(mercer, "Then flak by the base, before they land on my roof."));

            CreateDialogue("Dlg_C3_15_Ice",
                Say(ora, "The south ice breaks in two waves. The middle road opens at the same time."),
                Say(mercer, "So they swap doors. Sell what stares at the water, build in the middle."));

            CreateDialogue(LevelSpecs.NorthGlazeDialogue,
                Say(mercer, "Rail slug, dead centre. It slid off. It slid off!"),
                Say(ora, "Outer layer: clear ice, sealed. No joints. No damage below it."),
                Say(voss, "A Shardback with no cracks in it. Then we must make one. Cold first, then heat, all at once. Glass hates that, Spencer."));

            CreateDialogue("Dlg_C3_15_Won",
                Say(voss, "Two things. Your suit can drive the guns around you harder now. Only for a few seconds, or they melt."),
                Say(mercer, "And the glass ones?"),
                Say(voss, "Chill them with a Cryo, then roll a Lava Ball over them. No new gun, just good timing."));
        }
    }
}
