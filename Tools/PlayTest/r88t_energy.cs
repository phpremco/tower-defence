// Round 88t: the drone energy of the running level, for stills and checks. Tools/PlayTest/r88t_energy_arg.txt holds
// one word and a number: "add <n>" hands the store n points, "launch <index>" asks for the level's drone of that
// index as the Drones panel does (and reports the purse before and after), "focus <index>" puts the stick's focus on
// that drone's card (the description box opens), "show 0" only reports.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/r88t_energy_arg.txt").Trim().Split(' ');
int n = a.Length > 1 ? int.Parse(a[1]) : 0;
var drones = c.Level.Drones;
string did = a[0];
if (a[0] == "add") c.DroneEnergy.Add(n);
if (a[0] == "launch" && n < drones.Length)
{
    int money = c.Wallet.Money, energy = c.DroneEnergy.Stored, out0 = c.ActiveDrones(drones[n]);
    c.DroneRequested.Raise(drones[n]);
    did = "launch " + drones[n].name + ": out " + out0 + " -> " + c.ActiveDrones(drones[n]) + ", money " + money + " -> " + c.Wallet.Money + ", energy " + energy + " -> " + c.DroneEnergy.Stored;
}
var menu = UnityEngine.Object.FindAnyObjectByType<Game.UI.BaseMenuView>();
if (a[0] == "focus" && menu != null && n < drones.Length)
{
    c.BaseMenuOpen = true;
    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(menu.CardOf(drones[n]).gameObject);
}
if (a[0] == "unfocus") { c.BaseMenuOpen = false; UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null); }
var text = new System.Text.StringBuilder(did + "; energy " + c.DroneEnergy.Stored + "/" + c.DroneEnergy.Cap + ", wave " + c.WaveNumber + ", money " + c.Wallet.Money + "; bar '" + (menu != null ? menu.EnergyReadout : "no menu") + "'");
foreach (var d in drones)
{
    var card = menu != null ? menu.CardOf(d) : null;
    text.Append("; " + d.name + " " + d.EnergyCost + " " + (card != null && card.interactable ? "lit" : "dark") + " can " + c.CanLaunch(d));
}
return text.ToString();
