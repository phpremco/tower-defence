using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// The dialogues of Northern Crown's levels 1 to 5 (batch C3-L1): the script's lines (Docs/STORY.md, continent 3) kept word
    /// for word, and the round C3ART's proposals in the same voices. Which moment starts each one is in
    /// <see cref="LevelSpecs.NorthStory"/>.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateNorthDialogues01To05(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue("Dlg_C3_01_Start",
                Say(ora, "Enemy aggression: 60% higher than on previous continents."),
                Say(mercer, "So the easy part is over."));

            CreateDialogue("Dlg_C3_01_Air",
                Say(ora, "Air contacts north of the lake. They reach us in two waves."),
                Say(voss, "Skyrays, Spencer. Your ground guns barely touch them. Put coins aside for a Flak Turret, and build it on their way to the base."));

            CreateDialogue("Dlg_C3_01_Won",
                Say(ora, "Rimefall base secured. Power draw up 30%. Cause: cold."),
                Say(mercer, "I can't feel my trigger finger. Send coffee."),
                Say(voss, "Here is what bothers me, Spencer. They burrow for warmth. So why come north?"));

            CreateDialogue("Dlg_C3_02_Start",
                Say(ora, "Cavities under the snow, behind the first gates. Two of them."),
                Say(mercer, "The sand diggers grew a winter coat. Fine. Watch the snow."));

            CreateDialogue(LevelSpecs.NorthShardbackDialogue,
                Say(mercer, "They're covered in ice! My bullets do nothing. What is this?"),
                Say(ora, "Ice armour, grown in layers. Small-arms effect: negligible."),
                Say(voss, "One heavy hit beats ten small ones: the Railgun. Or let the Acid Sprayer eat the armour first. It's slow, so you have time."));

            CreateDialogue("Dlg_C3_02_Air",
                Say(ora, "Flyers over the far gully. Two waves out."),
                Say(mercer, "Skyrays again. Keep coins for a Flak Turret near the base."));

            CreateDialogue("Dlg_C3_02_Won",
                Say(voss, "I had one of those beetles on my table, Spencer. Chill a body to the core, and one hard hit breaks it. The bigger it is, the better it breaks."),
                Say(mercer, "So we get them colder first. That's a new one."));

            CreateDialogue("Dlg_C3_03_Start",
                Say(voss, "Put the Cryo next to the Railgun. Frozen ice breaks like glass. Our weapons work together, Spencer!"),
                Say(mercer, "One holds them still, one breaks them. I like this team."));

            CreateDialogue("Dlg_C3_03_Air",
                Say(ora, "Air contacts above the sound, closing on us."),
                Say(voss, "Nothing on the ice can stop them, Spencer. The Railgun and the Shatter only hit the ground. You need a Flak Turret."));

            CreateDialogue("Dlg_C3_04_Start",
                Say(ora, "The north bay is open water. It is cooling faster than the air explains."),
                Say(mercer, "And when it freezes, it's a road. Plan for three."));

            CreateDialogue("Dlg_C3_04_Air",
                Say(ora, "Skyrays over the plain, coming in low. They fly straight."),
                Say(mercer, "Wind's on their side. Anti-air before they get here."));

            CreateDialogue("Dlg_C3_04_Freeze",
                Say(mercer, "The wind stopped. I don't like that."),
                Say(ora, "Bay surface closing. It will carry them by the next wave."));

            CreateDialogue(LevelSpecs.NorthShiverlingDialogue,
                Say(ora, "Many small contacts. Counting. Still counting."),
                Say(mercer, "That's not a pack, that's the whole snowfield!"),
                Say(voss, "They huddle, and the huddle shields them from a blast. A Tesla jumps from one to the next, and a Laser Turret burns through them one by one."));

            CreateDialogue("Dlg_C3_04_Won",
                Say(voss, "They huddle, so a shell only kills the outside of the heap. I wired a Tesla coil into a Laser: the beam jumps from one to the next."),
                Say(mercer, "Let them huddle, then."));

            CreateDialogue("Dlg_C3_05_Start",
                Say(ora, "Two approaches. One climbs to us, one drops on us. The base is between them."),
                Say(mercer, "Guns on both sides, and nobody looks at the view."));

            CreateDialogue("Dlg_C3_05_Air",
                Say(ora, "Flyers over the north peak. Two waves out."),
                Say(voss, "They come over the col, not up the roads. Put anti-air by the base, Spencer, where both sides meet."));

            CreateDialogue("Dlg_C3_05_Won",
                Say(voss, "New tips for your sidearm, Spencer. I cut them from Shardback plate. Nothing else here was hard enough."),
                Say(mercer, "Their own armour. Doc, remind me never to make you angry."));
        }
    }
}
