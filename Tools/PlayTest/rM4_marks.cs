// S5 round M4: where the loaded level's landmark, first gate and base stand, as "name x z" per line, for aimed stills
// (rM4_stills.sh).
var session = Game.Core.Services.Get<Game.Levels.LevelSession>();
Game.Levels.LevelDefinition level = session.Level;
var text = new System.Text.StringBuilder();
System.Action<string, UnityEngine.Vector3> add = (name, at) => text.Append(name).Append(' ').Append(at.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(' ').Append(at.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(';');
foreach (Game.Levels.LevelLandmark landmark in level.Landmarks) add("landmark", level.Grid.CellToWorld(landmark.Cell));
if (level.Blockades.Length > 0) add("gate", level.Road.CentreOf(level.Blockades[0].Cell));
add("base", Game.Levels.LevelVisualBuilder.BasePosition(level));
return text.ToString();
