// S5 round M3: in the headless stage no view draws between two stills, so the creatures' animators are culled and only
// wake on the still's own render, writing the clips' pose over what the views laid on it in LateUpdate (shed rosettes
// came back in every still). The stills switch culling off for the models built after this; "off" in
// Tools/PlayTest/rM3_animate_arg.txt puts it back.
bool on = System.IO.File.ReadAllText("Tools/PlayTest/rM3_animate_arg.txt").Trim() != "off";
Game.Core.ModelClipPlayer.AlwaysAnimate = on;
return "always animate " + on;
