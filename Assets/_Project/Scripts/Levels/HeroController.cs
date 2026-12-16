using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Hero;
using Game.Platform;
using Game.Towers;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Creates the commander and connects it to the level: the posts it can hold (in front of every blockade and
    /// at the base), the shortcut keys, the "send hero here" request from a blockade's menu and the money the
    /// abilities cost. A slot that can charge (C2-F5b, Charged Slash) is followed from its press: a tap uses the slot's
    /// own ability on release, a hold charges the blade and its release lets the blow fall.
    /// </summary>
    public sealed class HeroController : MonoBehaviour
    {
        private const float SpotHeight = 0.07f;
        private const float SpotAlpha = 0.16f;
        /// <summary>The ability slot whose pad button is a held press of the next-post button.</summary>
        public const int HeldPostSlot = 2;

        private const float SpotMargin = 0.1f;
        private const float SpotEmission = 0.35f;
        // The painted rails carry their own falloff, so they show stronger than the old flat strip.
        private const float PaintedSpotAlpha = 0.55f;
        private static readonly Color SpotColor = new Color(0.78f, 0.8f, 0.86f);

        private LevelContext _context;
        private IInputProvider _input;
        private IReadOnlyList<Tower> _blockades;
        private Commander _hero;
        private readonly HeroAbilityHold _hold = new HeroAbilityHold();

        public void Initialize(LevelContext context, IInputProvider input, IReadOnlyList<Tower> blockades, Transform parent)
        {
            HeroDefinition definition = context.Level.Hero;
            if (definition == null)
            {
                return;
            }

            _context = context;
            _input = input;
            _blockades = blockades;

            GridMap grid = context.Level.Grid;
            RoadCorridor road = context.Level.Road;
            // C2-F1: a split centre base has a post per road that reaches it; every other base has the one.
            List<int> approaches = BaseFronts.ApproachPaths(context.Level);
            int basePosts = Mathf.Max(1, approaches.Count);
            var posts = new List<HeroPost>(blockades.Count + basePosts);
            var names = new string[blockades.Count + basePosts];
            var cells = new Vector2Int[blockades.Count + basePosts];

            // The blockade towers were spawned in the order of the level data, so the spot at the same index is the
            // cell the gate stands on; the hero holds the rung of the corridor one cell before it.
            BlockadeSpot[] spots = context.Level.Blockades;
            for (int i = 0; i < blockades.Count; i++)
            {
                Vector3 along = road.DirectionAt(spots[i].Cell);
                Vector3 stand = blockades[i].Position - along * grid.CellSize;
                posts.Add(new HeroPost(blockades[i], stand, -along));
                cells[i] = StandCell(spots[i].Cell, along);
                names[i] = Loc.Format("hero.post_gate", i + 1);
                CreateSpotMarker(stand, along, road.Width, grid.CellSize, parent);
            }

            Vector2Int[] main = context.Level.MainRoad;
            Vector2Int baseCell = main[main.Length - 1];
            Vector3 basePosition = context.Base.Position;
            Vector3 baseAlong = road.DirectionAt(baseCell);
            Vector3 baseStand = basePosition - baseAlong * grid.CellSize;
            posts.Add(new HeroPost(context.Base, baseStand, -baseAlong));
            cells[blockades.Count] = StandCell(baseCell, baseAlong);
            names[blockades.Count] = Loc.Get("hero.post_base");
            CreateSpotMarker(baseStand, baseAlong, road.Width, grid.CellSize, parent);
            int back = BaseFronts.FacingPath(context.Level.Paths, context.Level.RoadWidth);
            for (int a = 1; a < approaches.Count; a++)
            {
                // Another door of the base (the back, or the side on a three-door base): the hero stands a rung before it on that road, facing the walkers coming down it.
                Vector2Int end = BaseFronts.EndOf(context.Level, approaches[a]);
                Vector3 along = road.DirectionAt(end);
                Vector3 stand = basePosition - along * grid.CellSize;
                posts.Add(new HeroPost(context.Base, stand, -along));
                cells[blockades.Count + a] = StandCell(end, along);
                names[blockades.Count + a] = Loc.Get(approaches[a] == back ? "hero.post_base_back" : "hero.post_base_side");
                CreateSpotMarker(stand, along, road.Width, grid.CellSize, parent);
            }

            var go = new GameObject("Hero");
            go.transform.SetParent(parent, false);
            _hero = go.AddComponent<Commander>();
            _hero.Initialize(definition, context.Targets, posts, 0, context.GlobalModifiers, context.HeroPerks);
            // Field Repair mends the guns in reach; Gate Repair and Shockwave do not read the registry.
            _hero.SetStructures(context.Structures);
            go.AddComponent<HeroView>().Initialize(_hero);
            // The same budget the pooled blasts get (LevelBootstrapper): particles, half-size sheets, refraction.
            VfxQuality quality = Services.TryGet(out IPlatformSettings platform)
                ? new VfxQuality(platform.ParticleScale, platform.LowDetailModels, platform.DistortionEnabled)
                : VfxQuality.High;
            go.AddComponent<HeroAbilityView>().Initialize(_hero, quality);
            go.AddComponent<ChargedSlashView>().Initialize(_hero, quality);

            context.Hero = _hero;
            // In the structure registry the hero is a blocker and a target, like a gate that walks.
            context.Structures.Add(new HeroTarget(_hero));
            context.HeroPostNames = names;
            context.HeroPostCells = cells;

            _input.HeroPostPressed += OnNextPost;
            _input.HeroAbilityPressed += OnAbilityInput;
            _context.HeroSendRequested.Subscribe(OnSendHere);
            _context.HeroAbilityRequested.Subscribe(OnAbility);
            _context.HeroPostRequested.Subscribe(OnPostRequested);
        }

        private void OnDestroy()
        {
            if (_hero == null)
            {
                return;
            }

            _input.HeroPostPressed -= OnNextPost;
            _input.HeroAbilityPressed -= OnAbilityInput;
            _context.HeroSendRequested.Unsubscribe(OnSendHere);
            _context.HeroAbilityRequested.Unsubscribe(OnAbility);
            _context.HeroPostRequested.Unsubscribe(OnPostRequested);
        }

        private static Vector2Int StandCell(Vector2Int cell, Vector3 along) =>
            cell - new Vector2Int(Mathf.RoundToInt(along.x), Mathf.RoundToInt(along.z));

        // A glowing strip across the road shows the rung that is kept free for the hero, and where to click to move it there.
        private static void CreateSpotMarker(Vector3 position, Vector3 along, int widthCells, float cellSize, Transform parent)
        {
            var size = new Vector3(cellSize * (widthCells - SpotMargin), 0.02f, cellSize * (1f - SpotMargin));
            MarkerArt art = MarkerArt.Active;
            MeshRenderer painted = art != null ? art.Place(MarkerKind.HeroSpot, parent, "HeroSpot") : null;
            if (painted != null)
            {
                // README round 25b: two rails and a crest across the road in the post colour, a unit quad scaled to the rung.
                painted.transform.SetPositionAndRotation(position + Vector3.up * SpotHeight, Quaternion.LookRotation(along));
                painted.transform.localScale = new Vector3(size.x, 1f, size.z);
                MarkerArt.SetTint(painted, new MaterialPropertyBlock(), new Color(SpotColor.r, SpotColor.g, SpotColor.b, PaintedSpotAlpha));
                return;
            }

            GameObject marker = PlaceholderVisuals.CreatePrimitive(PrimitiveType.Cube, SpotColor, parent, position + Vector3.up * SpotHeight, size);
            marker.transform.rotation = Quaternion.LookRotation(along);
            marker.GetComponent<Renderer>().sharedMaterial = PlaceholderVisuals.TransparentMaterialFor(SpotColor, SpotAlpha, SpotEmission);
            marker.name = "HeroSpot";
        }

        private bool CanAct => _context.Outcome == LevelOutcome.Running && !_context.InputBlocked;

        private void OnNextPost() => OnPostRequested((_hero.PostIndex + 1) % _hero.PostCount);

        // The HUD buttons and the key come through here, so pause, dialogue and the end of the level gate them alike.
        // The camera follows the hero to its post, so the player watches the fight they just ordered.
        private void OnPostRequested(int postIndex)
        {
            if (TrySend(_hero, postIndex, CanAct))
            {
                _context.CameraFocusRequested.Raise(_hero.StandAt(_hero.PostIndex));
            }
        }

        /// <summary>Sends the hero to a post when the level lets the player act; false when the order was refused.</summary>
        public static bool TrySend(Commander hero, int postIndex, bool canAct)
        {
            if (!canAct || postIndex < 0 || postIndex >= hero.PostCount)
            {
                return false;
            }

            hero.MoveTo(postIndex);
            return true;
        }

        // The buttons of the device in use; the HUD's own buttons go to OnAbility at once.
        private void OnAbilityInput(int slot)
        {
            if (IsLongPostPress(slot, _input.ActiveDevice, _hero.AbilityAt(slot) != null))
            {
                OnNextPost();
                return;
            }

            OnAbility(slot);
        }

        /// <summary>
        /// On the pad the third ability is a held press of the next-post button. Until that ability is his a slow press of
        /// the button still means the next post, so nothing a player knew stops working.
        /// </summary>
        public static bool IsLongPostPress(int slot, InputDeviceKind device, bool hasAbility) =>
            slot == HeldPostSlot && device == InputDeviceKind.Gamepad && !hasAbility;

        // Every way in (key, gamepad trigger, HUD button) comes through here, so pause, dialogue and the end of the level
        // gate them all alike, and a press during the cooldown costs nothing: the price is paid only when the ability fires.
        private void OnAbility(int slot)
        {
            // A slot that can charge waits to see whether the press is a tap or a hold (Update).
            if (CanAct && _hero.HeldAt(slot) != null)
            {
                _hold.Press(slot);
                return;
            }

            OnTap(slot);
        }

        // C2-F5b: follows a press of a slot that can charge, in game time, while the level lets the player act (a pause or
        // a conversation holds the press as it is). A charge that cannot start (the blow cooling down) gives the tap at once.
        private void Update()
        {
            if (_hero == null || !_hold.Active || !CanAct)
            {
                return;
            }

            int slot = _hold.Slot;
            HeroAbilityState held = _hero.HeldAt(slot);
            if (held == null)
            {
                _hold.Cancel();
                return;
            }

            bool down = _input.HeroAbilityHeld(slot) || _context.HeroAbilityPointerHeld == slot;
            switch (_hold.Step(down, Time.deltaTime, held.Definition.HoldSeconds))
            {
                case HeroAbilityHoldStep.Tap:
                    OnTap(slot);
                    break;
                case HeroAbilityHoldStep.StartCharge:
                    if (!_hero.BeginCharge(slot))
                    {
                        _hold.Cancel();
                        OnTap(slot);
                    }

                    break;
                case HeroAbilityHoldStep.Release:
                    if (_hero.ReleaseCharge())
                    {
                        _context.Changed.Raise();
                    }

                    break;
            }
        }

        private void OnTap(int slot)
        {
            if (TryAbility(_hero, slot, CanAct, _context.Wallet))
            {
                _context.Changed.Raise();
            }
        }

        /// <summary>Uses a hero ability when the level lets the player act, the ability is ready and its price is paid.</summary>
        public static bool TryAbility(Commander hero, int slot, bool canAct, Wallet wallet)
        {
            if (!canAct || !hero.CanUse(slot))
            {
                return false;
            }

            int cost = hero.AbilityAt(slot).Definition.MoneyCost;
            if (cost > 0 && !wallet.TrySpend(cost))
            {
                return false;
            }

            return hero.TryUse(slot);
        }

        private void OnSendHere()
        {
            if (!CanAct)
            {
                return;
            }

            Tower selected = _context.SelectedPlacedTower;
            for (int i = 0; selected != null && i < _blockades.Count; i++)
            {
                if (_blockades[i] == selected)
                {
                    OnPostRequested(i);
                    _context.Changed.Raise();
                    return;
                }
            }
        }
    }
}
