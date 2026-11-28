// S5 round M5c: launches one harvest drone from its asset with the energy for it (for the mining still, rM5c_stills.sh).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext context)) { return "no context"; }
var drone = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Drones.DroneDefinition>("Assets/_Project/Data/Drones/HarvestDrone.asset");
if (drone == null) { return "no harvest drone asset"; }
context.Wallet.Add(1000);
context.DroneEnergy.Add(drone.EnergyCost);
context.DroneRequested.Raise(drone);
return "harvest drones: " + context.ActiveDrones(drone) + " blocked " + context.InputBlocked;
