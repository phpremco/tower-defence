using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// Dialogues of Ashen Reach levels 1 to 5 (round C2-F1, plan row C2-F7a). Lines marked "script" are Remco's
    /// (Docs/STORY.md, continent 2); every other line is a proposal and the current text until he edits it. The continent
    /// is the confident one ("we can handle this"), so the team sounds sure of itself while Voss keeps one eye on the
    /// ground. Which moment starts each one is in <see cref="LevelSpecs.AshenStory"/>; the level specs of C2_01 to C2_05
    /// take their rows from there when they are written.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static void CreateAshenDialogues01To05(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            // Script.
            CreateDialogue("Dlg_C2_01_Start",
                Say(mercer, "Second continent, second base. They know we're coming now."),
                Say(ora, "Expected resistance: manageable."));

            CreateDialogue("Dlg_C2_01_Won",
                Say(ora, "Ashfall base secured. Resistance: as projected."),
                Say(mercer, "Manageable. I could get used to that word."),
                Say(voss, "Don't. The ash out there keeps shifting, and not with the wind."));

            CreateDialogue("Dlg_C2_02_Start",
                Say(ora, "Two approach corridors. Both converge on the plaza."),
                Say(mercer, "Then the plaza is where we hold them."));

            CreateDialogue("Dlg_C2_03_Start",
                Say(voss, "These dunes are glass, Spencer. Something out here burns hot enough to melt sand."),
                Say(mercer, "Good thing we brought the big guns, then."));

            CreateDialogue("Dlg_C2_04_Start",
                Say(ora, "Fire Larva signatures along the cliff. Count: rising."),
                Say(mercer, "The little ones again. Lasers up front."));

            // Lead-in to the level's reward, Crysium Rounds (it debuts on level 5).
            CreateDialogue("Dlg_C2_04_Won",
                Say(voss, "I've been growing Crysium into your rounds. Next time, they won't stop at the first one."),
                Say(mercer, "Bullets that keep going. Now we're talking."));

            CreateDialogue("Dlg_C2_05_Start",
                Say(ora, "Crysium Rounds loaded. Each shot passes through its target into the next."),
                Say(mercer, "So they line up on the causeway, and I thread them. Fair trade."));
        }

        /// <summary>
        /// C2-F3: the Cryo Turret's debut on level 7 (<see cref="LevelSpecs.AshenCryo"/>), written ahead of its level. Voss's
        /// line is the script's (Docs/STORY.md, level 7); ORA's and Spencer's are proposals.
        /// </summary>
        private static void CreateAshenCryoDebut(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue(LevelSpecs.AshenCryoDebutDialogue,
                Say(voss, "Fight fire with cold. The Cryo Turret cools them down and slows them."),
                Say(ora, "Cryo Turret online. Fire bodies chill deeper than anything else on file."),
                Say(mercer, "So the lava walkers finally slow down. Put the guns where the cold is."));
        }

        /// <summary>
        /// Batch C2-L2: the dialogues of levels 6 to 10 but level 7's opening (above). Script lines (Docs/STORY.md,
        /// continent 2) are marked; every other line is a proposal. Level 6 shows the first fire walker and leads up to the
        /// Cryo Turret, level 8 the first digger, level 9 the sinkholes and the Charged Slash, level 10 ORA's first glitch
        /// (hint A) with the slash's debut.
        /// </summary>
        private static void CreateAshenDialogues06To10(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue("Dlg_C2_06_Start",
                Say(ora, "A lava river divides the sector. Two crossings, both on old spans."),
                Say(mercer, "Then nothing crosses except over a bridge. Guns on both banks."));

            // Script: the Slagstrider's first sighting.
            CreateDialogue("Dlg_C2_06_Strider",
                Say(mercer, "He walks right through the lava! What is this?"),
                Say(ora, "Heat-resistant tissue. Lava Ball ineffective."));

            // Lead-in to the level's reward, the Cryo Turret (it debuts on level 7).
            CreateDialogue("Dlg_C2_06_Won",
                Say(voss, "I had one of those fire walkers pulled out of the river. Something inside it stays cold. Give me a night."),
                Say(mercer, "Take the night, Doc. Next time they won't come in twos."));

            CreateDialogue("Dlg_C2_08_Start",
                Say(ora, "Surface unstable. The quicksand bays will not carry a gun."),
                Say(mercer, "Then we build on the ridges and let the road do the walking."));

            CreateDialogue("Dlg_C2_08_Digger",
                Say(mercer, "It just went under! ORA, where is it?"),
                Say(ora, "Subsurface movement. Tracking lost until it surfaces."),
                Say(voss, "Sand diggers. A blast still shakes them down there. A little."));

            CreateDialogue("Dlg_C2_09_Start",
                Say(voss, "The basin floor is hollow, Spencer. Two voids, right behind your forward gate."),
                Say(mercer, "Then the second gate gets guns of its own."));

            CreateDialogue("Dlg_C2_09_Sinkhole",
                Say(ora, "Ground collapse behind the forward gate. Hostiles emerging."),
                Say(mercer, "They're inside the line. Second gate, hold!"));

            // Lead-in to the level's reward, the Charged Slash (it debuts on level 10).
            CreateDialogue("Dlg_C2_09_Won",
                Say(voss, "Engineering has something for you: a capacitor in the grip of your blade. Hold it, and the next cut goes through the lot."),
                Say(mercer, "A blade that hits like a cannon. Tell engineering I owe them one."));

            // Script: ORA's first glitch (hint A). The last line is the Charged Slash's debut.
            CreateDialogue("Dlg_C2_10_Start",
                Say(ora, "No life forms detec... Correction. Burrowers detected."),
                Say(mercer, "Everything all right, ORA?"),
                Say(ora, "All systems nominal."),
                Say(mercer, "If you say so. Capacitor's charged: I hold the blade, and let go."));
        }
    

        /// <summary>
        /// Batch C2-L3: the dialogues of levels 11 to 15 but the openings of 13 and 15 (rounds C2-F4, C2-F5c). The company
        /// (Nova Terra Industries) speaks for the first time on this continent: a notice on level 11 that sets up level 12's
        /// message, whose words are the script's (Docs/STORY.md, level 12), with Spencer's answer. Level 12 leads up to the
        /// Decoy Beacon, level 14 to the Dash. Every other line is a proposal.
        /// </summary>
        private static void CreateAshenDialogues11To15(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer, SpeakerDefinition nti)
        {
            CreateDialogue("Dlg_C2_11_Start",
                Say(nti, "Ashen Reach output under review. A quota adjustment is pending."),
                Say(mercer, "Pending. That word never means less."),
                Say(ora, "The ridge holds the richest seam on file. The company has marked it."));

            CreateDialogue("Dlg_C2_11_Cut",
                Say(ora, "Movement in the quarry cut. They are using the company's own trench."),
                Say(mercer, "First gate, eyes west. They're coming up out of the cut."));

            CreateDialogue("Dlg_C2_12_Start",
                Say(voss, "The whole field sits on a furnace. The fire walkers climb straight out of those wells."),
                Say(mercer, "Then the wells get guns. Both roads, Doc, I know."));

            // Script: the company's message.
            CreateDialogue("Dlg_C2_12_Quota",
                Say(nti, "Excellent yield. Quota raised by 40%. Continue."),
                Say(mercer, "They don't even ask how we are."));

            CreateDialogue("Dlg_C2_12_Well",
                Say(ora, "The sealed well has broken open behind the forward gates."),
                Say(mercer, "Of course it has. Turn the second gate's guns around!"));

            // Lead-in to the level's reward, the Decoy Beacon (it debuts on level 13).
            CreateDialogue("Dlg_C2_12_Won",
                Say(voss, "The quota came with a crate of mining kit. There's a seismic thumper in it. The diggers might take its beat for prey."),
                Say(mercer, "A dinner bell for sand sharks. Bring it, Doc."));

            CreateDialogue("Dlg_C2_13_Sinkhole",
                Say(ora, "Void collapse behind the first gate. Siftjaws surfacing."),
                Say(voss, "There, Spencer. That's what the beacon is for."));

            CreateDialogue("Dlg_C2_14_Start",
                Say(ora, "Two calderas, three approaches. Fire walkers in the craters, diggers in the sand to the east."),
                Say(mercer, "Fire and sand at once. Cryo on the crater roads, then."));

            // Lead-in to the level's reward, the Dash (it debuts on level 15).
            CreateDialogue("Dlg_C2_14_Won",
                Say(voss, "Engineering put a second stage on your jetpack. Charged, it gets you to the next gate before they notice you've left."),
                Say(mercer, "Faster than the problem. I like it."));

            CreateDialogue("Dlg_C2_15_Glass",
                Say(ora, "The glass over the south road has shattered. A third approach is open."),
                Say(mercer, "Good thing I can dash now. South road, guns up!"));
        }

        /// <summary>
        /// Batch C2-L4: the dialogues of levels 16 to 19, where the waves grow longer and faster (Docs/STORY.md, continent 2,
        /// levels 16-19). Level 16 puts the base in the middle, level 17 floods a road, level 18 opens the crater floor and
        /// level 19 ends on the glow of the caldera ahead, the lead-in to the Cinder Matriarch on level 20. Every line is a
        /// proposal.
        /// </summary>
        private static void CreateAshenDialogues16To19(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer, SpeakerDefinition nti)
        {
            CreateDialogue("Dlg_C2_16_Start",
                Say(ora, "Base deployed at the centre of the ring. Approaches: west and east."),
                Say(mercer, "Two doors and us in the middle. Guns on both sides, and I'll fly between them."));

            CreateDialogue("Dlg_C2_16_Faster",
                Say(ora, "Wave intervals shortening. They are sending more, and sooner."),
                Say(voss, "They've stopped testing us, Spencer. This is a push."));

            CreateDialogue("Dlg_C2_17_Start",
                Say(voss, "The delta shifts every few hours. That south road won't be there for long."),
                Say(ora, "The north arm is cooling. Projected crossing: soon after the south road is lost."),
                Say(mercer, "So we build for a road that isn't there yet. Great."));

            CreateDialogue("Dlg_C2_17_Flood",
                Say(ora, "Lava has taken the south road. The north arm is passable."),
                Say(mercer, "There it is. North guns, wake up!"));

            CreateDialogue("Dlg_C2_18_Start",
                Say(nti, "Smelter site reactivation scheduled. Secure the crater."),
                Say(mercer, "Secure it. Sure. It's only full of them."),
                Say(voss, "Watch the sky as well. Something keeps the bats nesting over this crater."));

            CreateDialogue("Dlg_C2_18_Floor",
                Say(ora, "The crater floor is giving way behind the forward gates."),
                Say(mercer, "Beacon down, Doc's way. Let's pull them out of the sand."));

            CreateDialogue("Dlg_C2_19_Start",
                Say(ora, "Mesa summit. Four approaches: two roads, two flight lanes, and the glass is hollow underneath."),
                Say(mercer, "Everything at once, then. ORA, what's that glow past the edge?"),
                Say(ora, "Thermal source in the caldera to the north. Large. Inconclusive."));

            CreateDialogue("Dlg_C2_19_Glass",
                Say(ora, "The glass under the west road has broken. Hostiles surfacing."),
                Say(mercer, "West door, turn round! They're behind you."));

            // The lead-in to level 20: the Cinder Matriarch's caldera.
            CreateDialogue("Dlg_C2_19_Won",
                Say(voss, "That glow in the caldera is moving, Spencer. Something down there is laying eggs in the lava."),
                Say(mercer, "Then that's where we go next."),
                Say(ora, "Thermal source: rising."));
        }

        /// <summary>
        /// Batch C2-L5 (plan row C2-F7b folded in): the finale at the Cinder Matriarch's caldera and the end of the continent.
        /// Her own two lines play at her entrance (Dlg_Intro_CinderMatriarch); these frame it: the start, the alarm of her
        /// raid, her return on the last wave, her death and the win, whose first two lines are the script's and whose last
        /// points north, to the ice of the next continent.
        /// </summary>
        private static void CreateAshenDialogue20(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue("Dlg_C2_20_Start",
                Say(ora, "Caldera perimeter reached. One thermal source, under the lake."),
                Say(voss, "Everything we fought on this continent crawled out of that lava, Spencer. Whatever laid them is still in there."),
                Say(mercer, "Then we hold both roads and wait for mother."));

            CreateDialogue("Dlg_C2_20_Rise",
                Say(ora, "Thermal spike in the caldera. The surface is breaking."),
                Say(mercer, "Here she comes. Every gun on her: drive her back into the lake!"));

            CreateDialogue("Dlg_C2_20_Return",
                Say(ora, "The caldera is boiling. Single contact, rising."),
                Say(mercer, "She's back, and she's angry. This time she doesn't go under again."));

            CreateDialogue("Dlg_C2_20_Down",
                Say(mercer, "She's down. The lake's going quiet."),
                Say(ora, "Thermal source extinguished. Hostile movement: withdrawing."));

            // Script, with one line appended: the hook north (continent 3, the ice).
            CreateDialogue("Dlg_C2_20_Won",
                Say(mercer, "This went easier than I thought."),
                Say(voss, "Too easy. They're pulling back north. Why?"),
                Say(ora, "Hostile tracks lead north, towards the ice cap. Temperature there: falling."));
        }
    }
}
