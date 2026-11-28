// Round 88i: the play camera on a cell of the level at a zoom (1 shows the whole map), for the stills of a map.
// Tools/PlayTest/r88i_view_arg.txt: "<cell x> <cell y> <zoom>".
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var inv = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/r88i_view_arg.txt").Trim().Split(' ');
var rig = UnityEngine.Object.FindAnyObjectByType<Game.Levels.FixedCameraRig>();
if (rig == null) return "no camera rig";
var pan = rig.GetComponent<Game.Levels.CameraPanZoom>();
if (pan != null) pan.enabled = false;
UnityEngine.Vector3 focus = c.Level.Grid.CellToWorld(new UnityEngine.Vector2Int(int.Parse(a[0]), int.Parse(a[1])));
rig.SetView(focus, float.Parse(a[2], inv));
return "view " + focus.ToString("0.0") + " zoom " + a[2];
