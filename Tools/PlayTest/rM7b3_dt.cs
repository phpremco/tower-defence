// S5 round M7b-3: the frame the paused editor last ran ("frame, time, deltaTime"); arg file rM7b3_dt_arg.txt: "scale <x>" sets Time.timeScale.
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7b3_dt_arg.txt").Trim().Split(' ');
if (a[0] == "scale") UnityEngine.Time.timeScale = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
return "frame " + UnityEngine.Time.frameCount + " t " + UnityEngine.Time.time + " dt " + UnityEngine.Time.deltaTime + " scale " + UnityEngine.Time.timeScale + " paused " + UnityEditor.EditorApplication.isPaused;
