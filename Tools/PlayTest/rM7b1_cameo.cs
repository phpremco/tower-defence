// S5 round M7b-1: the cameo's body on every frame, drawn with the game's own camera over its rock (no focus moment; the
// roar is asked for after 1.2 s as the moment does). Counts the pixels the body changes; report = "frame:pixels".
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var spots = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.BurrowSpotView>();
var boss = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/Gravemaw.asset");
var point = c.Level.BurrowSpotAt(2);
var pan = UnityEngine.Object.FindAnyObjectByType<Game.Levels.CameraPanZoom>();
var camera = UnityEngine.Camera.main;
const int W = 640, H = 360;
var rt = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB);
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
System.Func<byte[]> draw = () =>
{
    float aspect = camera.aspect; camera.targetTexture = rt; camera.aspect = (float)W / H; camera.Render(); camera.targetTexture = null; camera.aspect = aspect;
    var was = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = was;
    return tex.GetRawTextureData();
};
System.IO.Directory.CreateDirectory("Logs/rM7b1/cameo");
pan.MayLeaveField = true;
pan.SetView(c.Level.BurrowRockAt(2), pan.PlayZoom);
UnityEditor.EditorApplication.isPaused = true;
for (int i = 0; i < 5; i++) UnityEditor.EditorApplication.Step();
spots.ShowCameo(point, boss);
var sb = new System.Text.StringBuilder();
for (int f = 0; f < 190; f++)
{
    pan.SetView(c.Level.BurrowRockAt(2), pan.PlayZoom);
    UnityEditor.EditorApplication.Step();
    var body = spots.CameoBody;
    if (f == 60 && body != null) body.GetComponent<Game.Enemies.CreatureDisplay>().Play(Game.Core.ModelClipRole.Roar);
    if (f == 130) spots.DiveCameo();
    if (body == null) { sb.Append(f + ":gone "); break; }
    var renderers = body.GetComponentsInChildren<UnityEngine.Renderer>();
    foreach (var r in renderers) r.forceRenderingOff = true;
    byte[] without = (byte[])draw().Clone();
    foreach (var r in renderers) r.forceRenderingOff = false;
    byte[] with = draw();
    int n = 0;
    for (int k = 0; k + 2 < with.Length; k += 3) if (System.Math.Abs(with[k] - without[k]) + System.Math.Abs(with[k + 1] - without[k + 1]) + System.Math.Abs(with[k + 2] - without[k + 2]) > 24) n++;
    sb.Append(f + ":" + n + " ");
    if (f % 20 == 0) System.IO.File.WriteAllBytes("Logs/rM7b1/cameo/f" + f.ToString("00000") + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex));
}
rt.Release();
System.IO.File.WriteAllText("Logs/rM7b1/cameo.txt", sb.ToString());
return sb.ToString();
