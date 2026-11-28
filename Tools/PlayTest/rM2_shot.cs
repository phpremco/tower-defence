// S5 round M2: r88m_ui_shot.cs with an aim. A third line in Tools/PlayTest/r88c_cam_arg.txt, "x z size", looks at that
// point of the field with that orthographic size for the one render and puts the camera back.
// Round 88m: r88c_cam_shot.cs for a still of the HUD that can be read zoomed in: the tilt-shift pass (a full-screen
// renderer feature) would blur an overlay canvas drawn through the camera, which the game never does, so it is switched
// off for the one render and put back. Same argument file (Tools/PlayTest/r88c_cam_arg.txt).
var tilt = new System.Collections.Generic.List<UnityEngine.Rendering.Universal.ScriptableRendererFeature>();
foreach (var feature in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.Universal.ScriptableRendererFeature>())
{
    if (feature.name == "TiltShift" && feature.isActive) { feature.SetActive(false); tilt.Add(feature); }
}
var lines = System.IO.File.ReadAllLines("Tools/PlayTest/r88c_cam_arg.txt");
var a = lines[0].Trim().Split(' ');
string png = lines[1].Trim();
int W = int.Parse(a[0]), H = int.Parse(a[1]);
bool ui = a.Length > 2 && a[2] == "ui";
var camera = UnityEngine.Camera.main;
if (camera == null) { foreach (var feature in tilt) feature.SetActive(true); return "no main camera"; }
var moved = new System.Collections.Generic.List<UnityEngine.Canvas>();
var hidden = new System.Collections.Generic.List<UnityEngine.Canvas>();
foreach (var canvas in UnityEngine.Object.FindObjectsByType<UnityEngine.Canvas>(UnityEngine.FindObjectsSortMode.None))
{
    if (!canvas.isRootCanvas || canvas.renderMode != UnityEngine.RenderMode.ScreenSpaceOverlay) continue;
    if (ui) { canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = camera.nearClipPlane + 0.5f; moved.Add(canvas); }
    else if (canvas.enabled) { canvas.enabled = false; hidden.Add(canvas); }
}
UnityEngine.Canvas.ForceUpdateCanvases();
var texture = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB);
float aspect = camera.aspect;
UnityEngine.Vector3 wasAt = camera.transform.position;
float wasSize = camera.orthographicSize;
if (lines.Length > 2 && lines[2].Trim().Length > 0)
{
    var aim = lines[2].Trim().Split(' ');
    var point = new UnityEngine.Vector3(float.Parse(aim[0], System.Globalization.CultureInfo.InvariantCulture), 0f, float.Parse(aim[1], System.Globalization.CultureInfo.InvariantCulture));
    // Along the view ray: the camera keeps its height and its angle and slides over the point.
    UnityEngine.Vector3 forward = camera.transform.forward;
    float t = (camera.transform.position.y - point.y) / -forward.y;
    camera.transform.position = point - forward * t;
    camera.orthographicSize = float.Parse(aim[2], System.Globalization.CultureInfo.InvariantCulture);
}
camera.targetTexture = texture;
camera.aspect = (float)W / H;
camera.Render();
camera.targetTexture = null;
camera.aspect = aspect;
camera.transform.position = wasAt;
camera.orthographicSize = wasSize;
var previous = UnityEngine.RenderTexture.active;
UnityEngine.RenderTexture.active = texture;
var image = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
image.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0);
image.Apply();
UnityEngine.RenderTexture.active = previous;
System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(png));
System.IO.File.WriteAllBytes(png, UnityEngine.ImageConversion.EncodeToPNG(image));
UnityEngine.Object.Destroy(image);
texture.Release();
UnityEngine.Object.Destroy(texture);
foreach (var canvas in moved) canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
foreach (var canvas in hidden) canvas.enabled = true;
foreach (var feature in tilt) feature.SetActive(true);
return "wrote " + png + " (tilt shift off for the still: " + tilt.Count + ")";
