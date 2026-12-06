// S5 round M7a: a real press through the Input System (rM7a_key_arg.txt: escape | pad | p | release).
string what = System.IO.File.ReadAllText("Tools/PlayTest/rM7a_key_arg.txt").Trim();
UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var keyboard = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
if (what == "pad" || what == "padup")
{
    var pad = UnityEngine.InputSystem.Gamepad.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
    var state = new UnityEngine.InputSystem.LowLevel.GamepadState();
    if (what == "pad") state = state.WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, state);
    return "queued " + what;
}
if (what == "padmove" || what == "padgone")
{
    var held = UnityEngine.InputSystem.Gamepad.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
    if (what == "padgone") { UnityEngine.InputSystem.InputSystem.RemoveDevice(held); return "gamepad removed"; }
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(held, new UnityEngine.InputSystem.LowLevel.GamepadState { rightStick = new UnityEngine.Vector2(0.9f, 0f) });
    return "queued a stick move";
}
if (what == "mouse" || what == "mouseup")
{
    // A real click on the Skip button: the mouse is put on its middle, pressed and let go.
    var mouse = UnityEngine.InputSystem.Mouse.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
    var view = UnityEngine.Object.FindAnyObjectByType<Game.UI.FocusMomentView>();
    var button = (UnityEngine.UI.Button)typeof(Game.UI.FocusMomentView).GetField("_skip", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(view);
    var rect = (UnityEngine.RectTransform)button.transform;
    var middle = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    var pressed = new UnityEngine.InputSystem.LowLevel.MouseState { position = middle };
    if (what == "mouse") pressed = pressed.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left);
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, pressed);
    return "queued " + what + " at " + middle + " of " + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height;
}
if (what == "release") { UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState()); return "queued release"; }
UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(what == "p" ? UnityEngine.InputSystem.Key.P : UnityEngine.InputSystem.Key.Escape));
return "queued " + what;
