using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Hero;
using Game.Levels;
using Game.Platform;
using Game.Towers;
using Game.UI;
using UnityEngine;

namespace Game.Boot
{
    /// <summary>
    /// Composition root of the generic Level scene: builds the level from the LevelDefinition in the LevelSession
    /// and wires the controllers. Which tower is available, and on which difficulty, comes entirely from data.
    /// </summary>
    public sealed class LevelBootstrapper : MonoBehaviour
    {
        [SerializeField] private FixedCameraRig _cameraRig;
        [SerializeField] private Camera _camera;

        // How far a level's build is after its setup, its scenery and its sound, for the loading screen (shares of its time
        // as measured on Shard Ridge, round 64); the gameplay is the last third.
        private const float SetupShare = 0.03f;
        private const float SceneryShare = 0.64f;
        private const float SoundShare = 0.7f;

        // Behind a loading screen (Game.UI.LevelLoader) the level is built a step a frame, so the screen keeps moving; without
        // one (a test, a probe, a scene played on its own) it is built in this frame as it always was.
        private void Start()
        {
            IEnumerator<float> build = Build();
            if (Services.TryGet(out ILevelLoadProgress progress))
            {
                StartCoroutine(BuildBehind(build, progress));
                return;
            }

            while (build.MoveNext())
            {
            }
        }

        private static IEnumerator BuildBehind(IEnumerator<float> build, ILevelLoadProgress progress)
        {
            while (build.MoveNext())
            {
                progress.Report(build.Current);
                yield return null;
            }

            // Also when the build gave up on a broken level: the screen must never stay up over the error.
            progress.Complete();
        }

        // The level's build in steps; each yields the share that is done.
        private IEnumerator<float> Build()
        {
            if (!Services.TryGet(out LevelSession session))
            {
                Debug.LogError("No LevelSession registered. Start the game from the Boot scene.", this);
                yield break;
            }

            LevelDefinition level = session.Level;
            var errors = new List<string>();
            if (!LevelValidator.Validate(level, errors))
            {
                Debug.LogError($"Level '{level.name}' is invalid:\n{string.Join("\n", errors)}", level);
                yield break;
            }

            WaveDefinition[] waves = session.Waves ?? level.GetWaves(session.Difficulty);
            if (waves == null)
            {
                Debug.LogError($"Level '{level.name}' has no waves for difficulty '{session.Difficulty.name}'.", level);
                yield break;
            }

            Services.TryGet(out PlaytestSettings debug);
            _cameraRig.Apply(level);
            IPlatformSettings platform = Services.Get<IPlatformSettings>();
            PostProcessingBuilder.Build(_camera, level.Theme, platform);
            ThemeLighting.Apply(level.Theme);
            yield return SetupShare;

            var routes = new Dictionary<int, GameObject>();
            var visuals = new GameObject("LevelVisuals").transform;
            IEnumerator<float> scenery = LevelVisualBuilder.BuildInSteps(level, visuals, routes, platform.ParticleScale, platform.FogEnabled);
            while (scenery.MoveNext())
            {
                yield return SetupShare + SceneryShare * scenery.Current;
            }

            // The level's generated ambience bed is synthesised the first time a theme asks for it and kept; made here, on a
            // step of its own, the music player finds it ready instead of making it in the frame that builds the gameplay.
            ProceduralSfx.Ambience(level.Theme.Ambience);
            yield return SoundShare;

            BuildGameplay(level, session.Difficulty, waves, debug, routes, session.Briefing, session.Loadout, session.StartingMoney);
            yield return 1f;
        }

        // The weapon combinations the player knows from the levels beaten (C3-F1). The debug unlock knows them all; a level
        // opened ahead of the save knows those of the levels before it; a level outside the campaign offers its own list.
        private static List<CombineRecipe> OfferedRecipes(LevelDefinition level, List<TowerDefinition> towers, ProgressService progress, bool unlockAll, bool openedAhead)
        {
            Services.TryGet(out CampaignCatalog campaign);
            if (unlockAll || CampaignRules.NodeOf(campaign, level) < 0)
            {
                return RecipeRules.Offered(level, null, towers);
            }

            var known = new HashSet<CombineRecipe>();
            RecipeRules.Owned(campaign, progress, known);
            if (openedAhead)
            {
                RecipeRules.TaughtBefore(campaign, level, known);
            }

            return RecipeRules.Offered(level, known, towers);
        }

        // The perks the hero can earn that the player has unlocked (the debug switch unlocks them all, like the weapons).
        private static List<HeroPerkDefinition> UnlockedPerks(HeroDefinition hero, ProgressService progress, bool unlockAll)
        {
            var perks = new List<HeroPerkDefinition>();
            if (hero == null)
            {
                return perks;
            }

            foreach (HeroPerkDefinition perk in hero.Perks)
            {
                if (perk != null && (unlockAll || progress.IsHeroPerkUnlocked(perk.Id)))
                {
                    perks.Add(perk);
                }
            }

            return perks;
        }

        // Developer mode: the expected player of this level instead of the save's upgrades, or null when it is off.
        private static ProgressService DevKit(LevelDefinition level, DifficultyProfile difficulty, UpgradeCatalog upgrades)
        {
            if (!ExpectedPlayerKit.IsOn || !Services.TryGet(out CampaignCatalog campaign) || !Services.TryGet(out UnlockTable unlocks))
            {
                return null;
            }

            return ExpectedPlayerKit.Create(campaign, upgrades, unlocks.StartingTowerIds, level, difficulty);
        }

        private void BuildGameplay(LevelDefinition level, DifficultyProfile difficulty, WaveDefinition[] waves, PlaytestSettings debug, Dictionary<int, GameObject> routes, bool briefing, IReadOnlyList<Game.PathObjects.PathObjectDefinition> loadout, int startingMoney)
        {
            bool unlockAll = debug != null && debug.UnlockAllWeapons;
            bool infiniteMoney = debug != null && debug.InfiniteMoney;
            // Calling the next wave early is every player's action (round 73); the developer fast-forward (the rest of a wave out at
            // once, no bonus) stays for tests and tools and only answers in developer mode.
            bool fastForward = debug != null && debug.DeveloperModeOn;
            WaveCallDefinition callRules = Services.TryGet(out CampaignCatalog rulesCatalog) && rulesCatalog.WaveCall != null ? rulesCatalog.WaveCall : WaveCallDefinition.Defaults;

            ProgressService progress = Services.Get<ProgressService>();
            var upgrades = Services.Get<UpgradeCatalog>();
            // What the level is played with. Rewards, story and creatures met always go to the player's own progress.
            ProgressService devKit = DevKit(level, difficulty, upgrades);
            ProgressService kit = devKit ?? progress;
            // The tier cap decides whether the blade stands at its top; without a campaign (a bare test level) nothing is capped.
            int tierCap = Services.TryGet(out CampaignCatalog tierCatalog) ? CampaignRules.UpgradeTierCap(tierCatalog, upgrades, kit) : UpgradeTiers.Unlimited;
            PlayerModifiers global = UpgradeEffects.ComputeGlobal(kit, upgrades, tierCap);
            var towerModifiers = new Dictionary<string, PlayerModifiers>();
            foreach (TowerDefinition tower in level.AvailableTowers)
            {
                towerModifiers[tower.Id] = UpgradeEffects.ComputeForTower(kit, upgrades, tower.Id);
            }

            // A merged gun wears the upgrades of the two guns it is made of (ruling 267).
            foreach (CombineRecipe recipe in level.Recipes)
            {
                if (recipe != null && recipe.Result != null)
                {
                    towerModifiers[recipe.Result.Id] = UpgradeEffects.ComputeForMerged(kit, upgrades, recipe.First.Id, recipe.Second.Id);
                }
            }

            // Blockades are not bought, so they only take the global upgrades (blockade strength).
            foreach (BlockadeSpot spot in level.Blockades)
            {
                towerModifiers[spot.Blockade.Id] = global;
            }

            // A level opened ahead of the save (the developer switch) is played with the reward weapons of the levels
            // before it, as its balance assumes; for this play only, nothing of it reaches the save.
            var jumped = new HashSet<string>();
            if (debug != null && debug.OpenAllLevels && Services.TryGet(out CampaignCatalog jumpCatalog))
            {
                CampaignRules.EarlierRewardTowers(jumpCatalog, level, jumped);
            }

            var towers = new List<TowerDefinition>();
            foreach (TowerDefinition tower in level.AvailableTowers)
            {
                if (unlockAll || jumped.Contains(tower.Id) || kit.IsTowerUnlocked(tower.Id))
                {
                    towers.Add(tower);
                }
            }

            var root = new GameObject("Gameplay").transform;
            var targets = new TargetRegistry();
            var structures = new StructureRegistry { GunDamageShare = difficulty.TowerDamageFactor };
            Services.TryGet(out VfxLibrary vfx);
            IPlatformSettings platformSettings = Services.Get<IPlatformSettings>();
            var quality = new VfxQuality(platformSettings.ParticleScale, platformSettings.LowDetailModels, platformSettings.DistortionEnabled);
            var projectiles = new ProjectilePool(targets, root, vfx, quality, _camera);
            int money = startingMoney >= 0 ? startingMoney : StartMoneyRule.For(level, difficulty);
            var wallet = new Wallet(money, infiniteMoney, difficulty.IncomeMultiplier);
            var baseHealth = new Health(level.BaseHealth + global.BaseHealthBonus);
            List<CombineRecipe> recipes = OfferedRecipes(level, towers, kit, unlockAll, debug != null && debug.OpenAllLevels);
            var context = new LevelContext(level, difficulty, wallet, baseHealth, targets, structures, projectiles, level.AvailableTowers, towers, towerModifiers, waves.Length, fastForward);
            context.BriefingPending = briefing && level.Briefing.Length > 0;
            LevelSession session = Services.Get<LevelSession>();
            context.Practice = session.Practice;
            context.BossIntros = briefing || session.BossIntros;
            context.GlobalModifiers = global;
            context.DevKit = devKit;
            context.SetRecipes(recipes);
            context.HeroPerks = UnlockedPerks(level.Hero, kit, unlockAll);
            foreach (Game.Drones.DroneDefinition drone in new[] { level.RepairDrone, level.HarvestDrone, level.AttackDrone })
            {
                if (drone != null)
                {
                    context.SetDroneModifiers(drone.name, UpgradeEffects.ComputeForDrone(kit, upgrades, drone.name));
                }
            }

            // The base stands on the field as a blocking structure, so the enemies that reach it besiege it. C2-F1: a split
            // centre base stands on the rung between its two road ends (BaseFronts), so the walkers of both roads reach it.
            Vector2Int[] mainRoad = level.MainRoad;
            Vector3 basePosition = BaseFronts.IsSplit(level) ? LevelVisualBuilder.BasePosition(level) : level.Road.CentreOf(mainRoad[mainRoad.Length - 1]);
            var baseStructure = new BaseStructure(basePosition, baseHealth);
            structures.Add(baseStructure);
            context.Base = baseStructure;
            Services.Register(context);

            IInputProvider input = Services.Get<IInputProvider>();
            var panZoom = _cameraRig.gameObject.AddComponent<CameraPanZoom>();
            panZoom.Initialize(context, _cameraRig, level, input);
            context.ReconPending = briefing;
            if (loadout != null)
            {
                context.SetLoadout(loadout);
            }

            var drones = new GameObject("Drones").AddComponent<DroneController>();
            drones.Initialize(context, root, session.RandomFor(LevelSession.OreStream));
            var spawner = new EnemySpawner(context, root, session.RandomFor(LevelSession.SpawnStream));
            var slime = new GameObject("Slime");
            slime.transform.SetParent(root, false);
            slime.AddComponent<SlimeFieldView>().Initialize(spawner.Slime);

            var controllers = new GameObject("Controllers");
            // The continent bosses' brains, before the level controller sends the first creature out.
            controllers.AddComponent<Game.Bosses.BossDirector>().Initialize(context, spawner, progress, waves);
            controllers.AddComponent<RouteVisibility>().Initialize(context, routes);
            var levelController = controllers.AddComponent<LevelController>();
            levelController.Initialize(context, waves, spawner, input, progress, callRules, fastForward, session.RandomFor(LevelSession.WaveStream));
            controllers.AddComponent<LevelEventView>().Initialize(context);
            // S5: a squall, a supply pod, and the seal of a road that opens or closes (views only; each listens to the
            // schedule the level controller has just made).
            controllers.AddComponent<LevelWeatherView>().Initialize(context);
            controllers.AddComponent<SquallSnowView>().Initialize(context);
            controllers.AddComponent<SupplyDropView>().Initialize(context);
            controllers.AddComponent<RouteSealView>().Initialize(context);
            controllers.AddComponent<RouteCrustView>().Initialize(context);
            controllers.AddComponent<SetPieceStageView>().Initialize(context);
            controllers.AddComponent<RouteSpanView>().Initialize(context);
            controllers.AddComponent<FilmNumbersView>().Initialize(context, _camera, UiKit.DefaultFont);
            var placement = controllers.AddComponent<PlacementController>();
            placement.Initialize(context, input, _camera, root);
            controllers.AddComponent<HeroController>().Initialize(context, input, placement.Blockades, root);
            if (context.Hero != null)
            {
                panZoom.SetView(context.Hero.transform.position, panZoom.PlayZoom);
            }

            _cameraRig.gameObject.AddComponent<CameraShaker>().Initialize(_cameraRig, context);
            // Ripples read the opaque texture, which only the high profile renders.
            if (Services.Get<IPlatformSettings>().DistortionEnabled)
            {
                controllers.AddComponent<RippleEffects>().Initialize(context);
            }

            var time = controllers.AddComponent<TimeController>();
            time.Initialize(context, input);
            controllers.AddComponent<ReconView>().Initialize(context, panZoom, time, input, routes);
            // Only where a player watches (as the story): without it, what asks for a moment simply happens.
            if (briefing)
            {
                controllers.AddComponent<FocusDirector>().Initialize(context, panZoom, time, input);
            }

            // Before the HUD: the story must see the level end before the result screen does.
            Services.TryGet(out CampaignCatalog campaign);
            StoryDefinition story = campaign != null ? campaign.Story : null;
            controllers.AddComponent<LevelStoryListener>().Initialize(context, time, input, progress, briefing, story != null ? story.ScanHints : null, story != null ? story.RearNestWarning : null, story != null ? story.GateTips : null, placement.Blockades, story != null ? story.HighGroundTip : null, story != null ? story.FrontSwingWarning : null);
            var mix = Services.Get<AudioMix>();
            controllers.AddComponent<SfxPlayer>().Initialize(context, mix, _cameraRig, spawner.Living, drones.Drones);
            controllers.AddComponent<MusicPlayer>().Initialize(context, mix);
            FindAnyObjectByType<BaseView>()?.Bind(context);
            // The spawn origins follow the director the level controller made; the route gates follow the gate spawns.
            foreach (SpawnOriginView origin in FindObjectsByType<SpawnOriginView>())
            {
                origin.Bind(context);
            }

            foreach (SpawnGateView gate in FindObjectsByType<SpawnGateView>())
            {
                gate.Bind(context);
            }

            var hud = controllers.AddComponent<HudView>();
            hud.Initialize(context, time, _camera);
        }
    }
}







