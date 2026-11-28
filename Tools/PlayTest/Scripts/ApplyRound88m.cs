/// <summary>
/// Round 88m without the full generator (Remco's rule): the story's hints again (the generator's "Scan hints" step),
/// which now hold Dr. Voss's call of the first swing of the waves' lean on a map of fronts (Dlg_Warn_FrontSwing, with
/// its loading tip). The waves are written by the solve stage (ApplyRound68.cs). Safe to run again.
///
/// The step writes the hints' lines as plain text; "Tools/Generate/Localisation Tables" turns them into keys. DO NOT
/// run that menu while the arena copies of round 88l (Arena_Bog, Arena_Ice, Arena_Lava, Arena_Ruins) still borrow
/// their level's keys as their texts: it gives each arena keys of its own whose English text is the borrowed key
/// (seen in round 88m; the four assets and en.data.txt were put back by hand and the four Dlg_Warn_FrontSwing lines
/// kept). Until that is fixed, add new data lines to en.data.txt by hand in the table's sorted place.
/// Run: unity command run_script --file Tools/PlayTest/Scripts/ApplyRound88m.cs --entry ApplyRound88m.Run --timeout_ms 300000 --timeout 360
/// </summary>
public static class ApplyRound88m
{
    public static string Run() => Game.Editor.ProjectGenerator.ApplyRound88mStory();
}
