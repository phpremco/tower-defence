using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Bosses
{
    /// <summary>
    /// The surfacing rocks of a level a burrowing boss may come up on (S5 3.8, decision D6; Drillhead Prime), view
    /// only: a mound of slabs with glowing seams beside the road at every one of the level's
    /// <see cref="LevelDefinition.BurrowSpots"/> (<see cref="LevelDefinition.BurrowRocks"/> says where) from wave 1,
    /// survey stakes round it, and hazard beacons round the colony rig. The rock of a spot that is announced heaves
    /// and pulses until the boss breaks out of it, then lies burst open while it cools. The level's cameo (the boss
    /// shows itself once, long before its fight) is played here too: its body rises out of the burst rock, stands for
    /// the cameo's seconds and sinks again, on the game's clock or on a focus moment's. The pieces are landmarks of the level's environment set; a level without
    /// spots, or a set without the pieces, gets nothing.
    /// </summary>
    public sealed class BurrowSpotView : MonoBehaviour
    {
        public const string DormantName = "SurfaceRock_Dormant";
        public const string TelegraphName = "SurfaceRock_Telegraph";
        public const string BurstName = "SurfaceRock_Burst";
        public const string StakeName = "SurveyStake";
        public const string BeaconName = "RigBeacon";

        // S5 M7a: the rocks lie beside the road (they lay flat on it, and creatures walked over them), so they stand up.
        private static readonly Vector3 DormantScale = new Vector3(0.8f, 1.1f, 0.8f);
        private static readonly Vector3 TelegraphScale = new Vector3(0.9f, 1.3f, 0.9f);
        private static readonly Vector3 BurstScale = new Vector3(0.9f, 1.2f, 0.9f);

        private const float DormantGlow = 1f;
        private const float TelegraphLow = 2f;
        private const float TelegraphHigh = 5f;
        private const float TelegraphPulse = 7f;
        private const float BurstGlow = 1.5f;
        private const float CooledGlow = 0.5f;
        private const float CoolSeconds = 6f;
        private const float BurstSeconds = 12f;

        // A telegraph nobody answers (the boss was stopped on its way) lies down again after this long past its time.
        private const float TelegraphGrace = 20f;
        private const float StakeRadius = 1.9f;
        private const int StakesPerRock = 3;
        private const float StakeTurn = 40f;
        private const int Beacons = 3;
        private const float BeaconRadius = 2.4f;
        private const float BeaconPulse = 6.28f;
        private const float BeaconDepth = 0.6f;
        private const float DustRadius = 1.7f;
        // Degrees from one rock to the next.
        private const float RockTurn = 77f;
        private const float CameoRise = 0.7f;
        private const float CameoSink = 0.9f;

        // The cameo's body lies across the whole burst rock, so whatever of the rock was above the ground stood through
        // its back, neck and legs. The cameo's rock is drawn after the ground and leaves no depth, and the body after the
        // rock: the ground still hides what is under it, and the rock hides nothing of the body. It stays so until it
        // wears another state: given back its depth with the body gone, its slabs jumped out of the dust.
        private const int BehindRockQueue = (int)RenderQueue.Geometry + 1;
        private const int CameoBodyQueue = (int)RenderQueue.Geometry + 2;

        // The cameo's rock does not change back in one frame: the rubble settles under the new mound that rises in it.
        private const float SettleSeconds = 2f;
        private const float SettleDepth = 0.7f;
        private const float SettledWidth = 0.3f;
        private const float SettledHeight = 0.02f;

        // It roars once it stands, and the burst rock lies in view for a moment after it has gone.
        private const float CameoRest = 0.3f;

        // Its dust on a focus moment's clock (the game's bursts stand still with the game).
        private const int SceneDustRise = 34;
        private const int SceneDustOpen = 14;
        private const int SceneDustSink = 18;
        private const float CameoKick = 0.8f;
        private const float GroundLift = 0.02f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        // S5 M6b: the cameo's body at rest was dark on Drillhead Prime's night ground (only the rock and the dust read):
        // a warm rim, its own glow lifted, and a pale ring of dust where it breaks the ground.
        private static readonly Color CameoRim = new Color(1f, 0.8f, 0.6f);
        // S5 M7a: seen close in its focus moment, 2.2 and 3 burnt the open crown out to a white flower.
        private const float CameoRimStrength = 1.3f;
        private const float CameoGlow = 1f;
        private const float CameoDustRadius = 2.6f;
        private static readonly Color CameoDust = new Color(0.95f, 0.86f, 0.72f);
        private static readonly Color Dust = new Color(0.5f, 0.44f, 0.38f);
        private static readonly Color Earth = new Color(1f, 0.55f, 0.25f);

        private enum State
        {
            Dormant = 0,
            Telegraph = 1,
            Burst = 2,
        }

        private sealed class Rock
        {
            // The spot's own point on the road: what the game knows it by.
            public Vector3 Spot;
            public Vector3 At;
            public Transform Holder;
            public Transform Body;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public State State;
            public float Age;
            public float Seconds;

            // Burst by the cameo: it settles at its end instead of changing back at once.
            public bool Cameo;
        }

        private readonly List<Rock> _rocks = new List<Rock>();
        private readonly EnvironmentMesh[] _pieces = new EnvironmentMesh[3];
        private readonly Material[] _materials = new Material[3];
        private readonly Color[] _emissions = new Color[3];
        private LevelContext _context;
        private Material _beaconMaterial;
        private Color _beaconEmission;
        private float _beaconPhase;
        private Transform _cameoBody;
        private Vector3 _cameoGround;
        private float _cameoDepth;
        private float _cameoAge;
        private bool _cameoSinking;
        private float _cameoStand = float.PositiveInfinity;
        private bool _cameoRoared;
        private EnemyDefinition _cameoBoss;
        // Its real way out, shown in a focus moment; null for the plain cameo.
        private CameoRise _cameoWay;
        private CreatureDisplay _cameoDisplay;
        private Rock _cameoRock;
        private bool _cameoRising;
        private Rock _opened;
        private FocusDirector _cameoScene;
        private ParticleSystem _sceneDust;
        private Rock _behind;
        private Mesh _behindMesh;
        private Material _behindMaterial;
        private Rock _settling;
        private Transform _rubble;
        private float _settleAge;

        /// <summary>The rocks of the level, or null when it names no spots or its set has no rock.</summary>
        public static BurrowSpotView Create(LevelContext context, Transform parent, ColonyRigView rig)
        {
            LevelDefinition level = context.Level;
            EnvironmentSet set = level.Theme != null ? level.Theme.Environment : null;
            if (level.BurrowSpots.Length == 0 || set == null || set.Landmark(DormantName) == null)
            {
                return null;
            }

            var view = new GameObject("BurrowSpots").AddComponent<BurrowSpotView>();
            view.transform.SetParent(parent, false);
            view.Build(context, set, rig);
            return view;
        }

        private void Build(LevelContext context, EnvironmentSet set, ColonyRigView rig)
        {
            _context = context;
            bool low = ModelQuality.IsLow;
            string[] names = { DormantName, TelegraphName, BurstName };
            for (int i = 0; i < names.Length; i++)
            {
                // A set without the heaved or the burst rock keeps the dormant one in that state.
                _pieces[i] = set.Landmark(names[i]) ?? _pieces[0];
                _materials[i] = new Material(_pieces[i].MaterialFor(low));
                _emissions[i] = _materials[i].HasProperty(EmissionColorId) ? _materials[i].GetColor(EmissionColorId) : Color.black;
            }

            LevelDefinition level = context.Level;
            EnvironmentMesh stake = set.Landmark(StakeName);
            for (int i = 0; i < level.BurrowSpots.Length; i++)
            {
                Vector3 at = level.BurrowRockAt(i);
                Vector2Int cell = level.Grid.WorldToCell(at);
                at.y = (level.Grid.Contains(cell) ? level.Terrain.HeightAt(cell) : 0f) + GroundLift;
                // Turned from one step on, so the first rock does not stand square to the map either.
                Rock rock = BuildRock(at, i + 1);
                rock.Spot = level.BurrowSpotAt(i);
                _rocks.Add(rock);
                if (stake != null)
                {
                    BuildStakes(level, stake, at, i + 1, low);
                }
            }

            EnvironmentMesh beacon = set.Landmark(BeaconName);
            if (beacon != null && rig != null)
            {
                BuildBeacons(beacon, rig.transform.position, low);
            }
        }

        private Rock BuildRock(Vector3 at, int index)
        {
            var rock = new Rock { At = at };
            rock.Holder = new GameObject("SurfaceRock").transform;
            rock.Holder.SetParent(transform, false);
            // Each rock is turned a little differently, so several of the same plate do not read as stamped.
            rock.Holder.SetPositionAndRotation(at, Quaternion.Euler(0f, index * RockTurn, 0f));
            rock.Body = new GameObject("Mesh").transform;
            rock.Body.SetParent(rock.Holder, false);
            rock.Filter = rock.Body.gameObject.AddComponent<MeshFilter>();
            rock.Renderer = rock.Body.gameObject.AddComponent<MeshRenderer>();
            rock.Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Wear(rock, State.Dormant);
            return rock;
        }

        private void BuildStakes(LevelDefinition level, EnvironmentMesh stake, Vector3 centre, int index, bool low)
        {
            for (int i = 0; i < StakesPerRock; i++)
            {
                float angle = (StakeTurn + index * 31f + i * 360f / StakesPerRock) * Mathf.Deg2Rad;
                Vector3 at = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * StakeRadius;
                Vector2Int cell = level.Grid.WorldToCell(at);
                // A stake stands beside the road, never on it and never in the pit; a rock at the field's edge has stakes
                // outside it.
                bool onField = level.Grid.Contains(cell);
                if (onField && (level.Road.IsRoad(cell) || level.Terrain.IsLiquid(cell)))
                {
                    continue;
                }

                at.y = onField ? level.Terrain.HeightAt(cell) : 0f;
                Place(stake, stake.MaterialFor(low), at, Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f), "SurveyStake");
            }
        }

        private void BuildBeacons(EnvironmentMesh beacon, Vector3 rig, bool low)
        {
            _beaconMaterial = new Material(beacon.MaterialFor(low));
            _beaconEmission = _beaconMaterial.HasProperty(EmissionColorId) ? _beaconMaterial.GetColor(EmissionColorId) : Color.black;
            for (int i = 0; i < Beacons; i++)
            {
                float angle = (90f + i * 360f / Beacons) * Mathf.Deg2Rad;
                Vector3 at = rig + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * BeaconRadius;
                Place(beacon, _beaconMaterial, at, Quaternion.Euler(0f, i * 120f, 0f), "RigBeacon");
            }
        }

        private void Place(EnvironmentMesh piece, Material material, Vector3 at, Quaternion facing, string label)
        {
            Transform holder = new GameObject(label).transform;
            holder.SetParent(transform, false);
            holder.SetPositionAndRotation(at, facing);
            Transform body = new GameObject("Mesh").transform;
            body.SetParent(holder, false);
            Matrix4x4 node = piece.Node;
            body.localPosition = node.GetColumn(3);
            body.localRotation = node.rotation;
            body.localScale = node.lossyScale;
            body.gameObject.AddComponent<MeshFilter>().sharedMesh = piece.Mesh;
            body.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _materials.Length; i++)
            {
                Destroy(_materials[i]);
            }

            if (_beaconMaterial != null)
            {
                Destroy(_beaconMaterial);
            }

            if (_behindMesh != null)
            {
                Destroy(_behindMesh);
            }

            if (_behindMaterial != null)
            {
                Destroy(_behindMaterial);
            }
        }

        /// <summary>The spot nearest this point heaves and pulses: the boss comes up there in about this many seconds.</summary>
        public void Announce(Vector3 at, float seconds)
        {
            Rock rock = Nearest(at);
            if (rock == null)
            {
                return;
            }

            Wear(rock, State.Telegraph);
            rock.Seconds = Mathf.Max(0.1f, seconds) + TelegraphGrace;
            DustAt(rock.At, false);
        }

        /// <summary>
        /// The boss starts to come up. Out of a known spot's rock, that rock opens before any of the body shows; anywhere
        /// else no rock opens. A rock that was announced but is not used lies down again.
        /// </summary>
        public void Open(BossRise rise)
        {
            _opened = rise.KnownSpot.HasValue ? Nearest(rise.KnownSpot.Value) : null;
            LowerAnnounced(_opened);
            if (_opened == null)
            {
                return;
            }

            Burst(_opened);
            // Only in a scene: bots and tools get nothing the old game did not have.
            if (_context.FocusActive)
            {
                SceneDust(_opened.At, SceneDustOpen);
            }
        }

        /// <summary>A rise is not shown any more (its boss died, the level ended): no announced rock stays raised for it.</summary>
        public void Cancel()
        {
            _opened = null;
            LowerAnnounced(null);
        }

        private void LowerAnnounced(Rock except)
        {
            for (int i = 0; i < _rocks.Count; i++)
            {
                if (_rocks[i] != except && _rocks[i].State == State.Telegraph)
                {
                    Wear(_rocks[i], State.Dormant);
                }
            }
        }

        /// <summary>The ground breaks: dust at the rock it comes out of, or where it broke out without one.</summary>
        // The burst draws from the game's random stream, so it keeps its moment and its number.
        public void Surface(Vector3 at) => DustAt(_opened != null ? _opened.At : at, true);

        private void Burst(Rock rock)
        {
            Wear(rock, State.Burst);
            rock.Seconds = BurstSeconds;
        }

        /// <summary>Where the rock of the spot nearest this point lies.</summary>
        public Vector3 RockAt(Vector3 spot)
        {
            Rock rock = Nearest(spot);
            return rock != null ? rock.At : spot;
        }

        /// <summary>How long a cameo that stands this long takes on a focus moment's clock, from the burst to the rest after it.</summary>
        public float CameoSeconds(float stand) => CameoRise + stand + CameoSink + CameoRest;

        /// <summary>
        /// The cameo: the boss's body rises out of the rock of the spot at this point, its face to the road, roars and
        /// stands there until <see cref="DiveCameo"/>.
        /// </summary>
        /// <param name="scene">The focus moment it is shown in, whose clock it then runs on; null for the game's.</param>
        /// <param name="stand">In a focus moment: the seconds it stands before it sinks again by itself.</param>
        /// <param name="way">In a focus moment: its real way out, which it then rears up from; null for the plain cameo.</param>
        public void ShowCameo(Vector3 at, EnemyDefinition boss, FocusDirector scene = null, float stand = float.PositiveInfinity, CameoRise way = null)
        {
            Rock rock = Nearest(at);
            if (rock == null || boss == null || boss.Art == null)
            {
                return;
            }

            _cameoBoss = boss;
            if (scene != null && way != null)
            {
                ShowRise(rock, boss, scene, stand, way);
                return;
            }

            Burst(rock);
            if (scene == null)
            {
                DustAt(rock.At, true);
            }

            HideCameo();
            rock.Cameo = true;
            PutBehind(rock);
            _cameoRising = true;
            _cameoScene = scene;
            _cameoStand = stand;
            _cameoRoared = false;
            _cameoBody = CreatureDisplay.Build(transform, boss);
            if (scene != null)
            {
                _cameoBody.GetComponent<CreatureDisplay>().Clock = () => scene.DeltaTime;
            }

            LiftCameo(_cameoBody);
            _cameoDepth = Mathf.Max(1f, boss.Art.Height * boss.Scale * boss.Art.Scale);
            Vector3 facing = OffRoadRoute.NearestRoadCellWorld(_context.Level, rock.At) - rock.At;
            facing.y = 0f;
            facing = facing.sqrMagnitude > 0.01f ? facing.normalized : Vector3.right;
            // A displayed creature faces -Z (CreatureDisplay).
            _cameoGround = rock.At;
            _cameoBody.SetPositionAndRotation(rock.At + Vector3.down * _cameoDepth, Quaternion.LookRotation(-facing, Vector3.up));
            _cameoAge = 0f;
            _cameoSinking = false;
            _context.BossImpact.Raise(CameoKick);
            CameoDustAt(SceneDustRise, CameoDustRadius);
        }

        // The rock heaves first; the body waits out of sight under its real hole.
        private void ShowRise(Rock rock, EnemyDefinition boss, FocusDirector scene, float stand, CameoRise way)
        {
            HideCameo();
            _cameoWay = way;
            _cameoRock = rock;
            _cameoScene = scene;
            _cameoStand = stand;
            _cameoRoared = false;
            _cameoRising = false;
            _cameoSinking = false;
            _cameoAge = 0f;
            _cameoBody = CreatureDisplay.Build(transform, boss);
            _cameoDisplay = _cameoBody.GetComponent<CreatureDisplay>();
            _cameoDisplay.Clock = () => scene.DeltaTime;
            LiftCameo(_cameoBody);
            _cameoDepth = Mathf.Max(1f, boss.Art.Height * boss.Scale * boss.Art.Scale);
            _cameoGround = new Vector3(way.Start.x, rock.At.y - GroundLift, way.Start.z);
            // A displayed creature faces -Z (CreatureDisplay).
            _cameoBody.SetPositionAndRotation(_cameoGround + Vector3.down * _cameoDepth, Quaternion.LookRotation(-way.Facing, Vector3.up));
            // Never its idle: that pose has a slab of the open rock through its neck.
            _cameoDisplay.Rest(ModelClipRole.SurfaceThrow, way.ShowTo);
            _cameoDisplay.Pose(ModelClipRole.SurfaceThrow, 0f);
        }

        private void BreakCameoRock()
        {
            _cameoRising = true;
            Burst(_cameoRock);
            // B2 merge (rulings 116, 168 1A): the rise's rock is drawn behind the body like the plain cameo's (F3 v3), and
            // settles at its end. After Burst, whose Wear clears both.
            _cameoRock.Cameo = true;
            PutBehind(_cameoRock);
            // The kick draws its shake from the game's random stream.
            using (RandomHold.Begin())
            {
                _context.BossImpact.Raise(CameoKick);
            }

            CameoDustAt(SceneDustRise, CameoDustRadius);
        }

        // Dust of the cameo: the game's own burst, or in a focus moment a puff that runs while the game is held.
        private void CameoDustAt(int puffs, float radius)
        {
            ProjectilePool projectiles = _context.Projectiles;
            if (_cameoScene == null)
            {
                if (projectiles != null)
                {
                    projectiles.PlayBurst(new Vector3(_cameoGround.x, 0f, _cameoGround.z), radius, projectiles.Vfx.Death, CameoDust);
                }

                return;
            }

            SceneDust(_cameoGround, puffs);
        }

        // Runs while the game is held, and leaves the game's random stream alone.
        private void SceneDust(Vector3 at, int puffs)
        {
            using (RandomHold.Begin())
            {
                EmitSceneDust(at, puffs);
            }
        }

        private void EmitSceneDust(Vector3 at, int puffs)
        {
            if (_sceneDust == null)
            {
                _sceneDust = ParticleKit.UseSmoke(ParticleKit.Create(transform, "CameoDust", Vector3.zero, new Color(CameoDust.r, CameoDust.g, CameoDust.b, 0.55f), 0.8f, 1.7f, 0.5f, 1.1f, 0.8f, 3f, -0.03f, 80, 1f));
                ParticleSystem.MainModule main = _sceneDust.main;
                main.useUnscaledTime = true;
            }

            _sceneDust.transform.position = at + Vector3.up * 0.3f;
            _sceneDust.Emit(puffs);
        }

        // The display's materials are its own copies (CreatureModel frees them with the body), so they are lifted in place.
        private static void LiftCameo(Transform body)
        {
            foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>())
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null)
                    {
                        continue;
                    }

                    material.renderQueue = Mathf.Max(material.renderQueue, CameoBodyQueue);
                    if (material.HasProperty(RimColorId))
                    {
                        material.SetColor(RimColorId, CameoRim);
                    }

                    if (material.HasProperty(RimStrengthId))
                    {
                        material.SetFloat(RimStrengthId, CameoRimStrength);
                    }

                    if (material.HasProperty(EmissionColorId))
                    {
                        material.SetColor(EmissionColorId, material.GetColor(EmissionColorId) * CameoGlow);
                    }
                }
            }
        }

        /// <summary>The cameo is over: the body sinks back into the rock.</summary>
        public void DiveCameo()
        {
            if (_cameoBody != null && !_cameoRising)
            {
                // A body that never came up leaves no dust behind.
                DropCameo();
            }
            else if (_cameoBody != null && !_cameoSinking)
            {
                _cameoSinking = true;
                _cameoAge = 0f;
                CameoDustAt(SceneDustSink, DustRadius);
            }
        }

        /// <summary>The rock of this spot lies down again when it was announced but never opened (skipped on the way there).</summary>
        public void LowerUnused(Vector3 spot)
        {
            Rock rock = Nearest(spot);
            if (rock != null && rock.State == State.Telegraph)
            {
                Wear(rock, State.Dormant);
            }
        }

        /// <summary>How many rocks heave, announced and not yet open (for tests).</summary>
        public int Raised
        {
            get
            {
                int raised = 0;
                for (int i = 0; i < _rocks.Count; i++)
                {
                    raised += _rocks[i].State == State.Telegraph ? 1 : 0;
                }

                return raised;
            }
        }

        /// <summary>True while the cameo's body is in view (for probes).</summary>
        public Transform CameoBody => _cameoBody;

        private void HideCameo()
        {
            if (_cameoBody != null)
            {
                Destroy(_cameoBody.gameObject);
                _cameoBody = null;
            }

            _cameoDisplay = null;
            _cameoWay = null;
        }

        /// <summary>
        /// The same triangles, the furthest along the view first. A rock that leaves no depth cannot sort itself, and the
        /// camera never turns, so one order holds for the whole cameo.
        /// </summary>
        public static int[] FarToNear(Vector3[] points, int[] triangles, Vector3 view)
        {
            var order = new int[triangles.Length / 3];
            var nearness = new float[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
                Vector3 sum = points[triangles[3 * i]] + points[triangles[3 * i + 1]] + points[triangles[3 * i + 2]];
                nearness[i] = -Vector3.Dot(sum, view);
            }

            Array.Sort(nearness, order);
            var sorted = new int[triangles.Length];
            for (int i = 0; i < order.Length; i++)
            {
                Array.Copy(triangles, 3 * order[i], sorted, 3 * i, 3);
            }

            return sorted;
        }

        // Once per cameo. The unit shader without its rim lights it as the scenery's does, and can leave the depth alone.
        private void PutBehind(Rock rock)
        {
            Camera view = Camera.main;
            Mesh mesh = rock.Filter.sharedMesh;
            Shader shader = Shader.Find(SurfaceMaterials.UnitShaderName);
            if (view == null || shader == null || !mesh.isReadable)
            {
                return;
            }

            if (_behindMaterial == null)
            {
                _behindMaterial = new Material(_materials[(int)State.Burst]) { shader = shader, renderQueue = BehindRockQueue };
                _behindMaterial.SetFloat(RimStrengthId, 0f);
                _behindMaterial.SetFloat(ZWriteId, 0f);

                // Nor in the depth other effects read: its shading would lie over the body.
                _behindMaterial.SetShaderPassEnabled("DepthOnly", false);
                _behindMaterial.SetShaderPassEnabled("DepthNormals", false);
            }

            PutBack();
            Vector3[] points = mesh.vertices;
            rock.Body.TransformPoints(points);
            _behind = rock;
            _behindMesh = Instantiate(mesh);
            _behindMesh.triangles = FarToNear(points, mesh.triangles, view.transform.forward);
            rock.Filter.sharedMesh = _behindMesh;
            rock.Renderer.sharedMaterial = _behindMaterial;
        }

        private void PutBack()
        {
            if (_behind == null)
            {
                return;
            }

            // Usually it wears another state by now, with that state's own mesh and material.
            if (_behind.Filter.sharedMesh == _behindMesh)
            {
                _behind.Filter.sharedMesh = _pieces[(int)State.Burst].Mesh;
                _behind.Renderer.sharedMaterial = _materials[(int)State.Burst];
            }

            Destroy(_behindMesh);
            _behind = null;
            _behindMesh = null;
        }

        private Rock Nearest(Vector3 at)
        {
            Rock best = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < _rocks.Count; i++)
            {
                Vector3 offset = _rocks[i].Spot - at;
                offset.y = 0f;
                if (offset.sqrMagnitude < bestDistance)
                {
                    bestDistance = offset.sqrMagnitude;
                    best = _rocks[i];
                }
            }

            return best;
        }

        // The rock is dormant again at once; only its look gets there over a moment, from exactly how it lay.
        private void Settle(Rock rock)
        {
            if (_rubble == null)
            {
                _rubble = new GameObject("CameoRubble").transform;
                _rubble.SetParent(transform, false);
                Transform body = new GameObject("Mesh").transform;
                body.SetParent(_rubble, false);
                body.localPosition = rock.Body.localPosition;
                body.localRotation = rock.Body.localRotation;
                body.localScale = rock.Body.localScale;
                body.gameObject.AddComponent<MeshFilter>().sharedMesh = _pieces[(int)State.Burst].Mesh;
                MeshRenderer drawn = body.gameObject.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = _materials[(int)State.Burst];
                drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            EndSettle();
            Wear(rock, State.Dormant);
            _rubble.SetPositionAndRotation(rock.At, rock.Holder.rotation);
            _rubble.gameObject.SetActive(true);
            _settling = rock;
            _settleAge = 0f;
            TickSettle(0f);
        }

        private void TickSettle(float dt)
        {
            if (_settling == null)
            {
                return;
            }

            _settleAge += dt;
            float share = Mathf.SmoothStep(0f, 1f, _settleAge / SettleSeconds);
            _settling.Holder.position = _settling.At + Vector3.down * (SettleDepth * (1f - share));
            float width = Mathf.Lerp(1f, SettledWidth, share);
            _rubble.localScale = Vector3.Scale(BurstScale, new Vector3(width, Mathf.Lerp(1f, SettledHeight, share), width));
            if (_settleAge >= SettleSeconds)
            {
                EndSettle();
            }
        }

        private void EndSettle()
        {
            if (_settling != null)
            {
                _settling.Holder.position = _settling.At;
                _settling = null;
                _rubble.gameObject.SetActive(false);
            }
        }

        private void Wear(Rock rock, State state)
        {
            if (rock == _settling)
            {
                EndSettle();
            }

            EnvironmentMesh piece = _pieces[(int)state];
            Matrix4x4 node = piece.Node;
            rock.Body.localPosition = node.GetColumn(3);
            rock.Body.localRotation = node.rotation;
            rock.Body.localScale = node.lossyScale;
            rock.Filter.sharedMesh = piece.Mesh;
            rock.Renderer.sharedMaterial = _materials[(int)state];
            rock.Holder.localScale = state == State.Dormant ? DormantScale : state == State.Telegraph ? TelegraphScale : BurstScale;
            rock.State = state;
            rock.Age = 0f;
            rock.Cameo = false;
            if (rock == _behind)
            {
                PutBack();
            }
        }

        private void DustAt(Vector3 at, bool burst)
        {
            ProjectilePool projectiles = _context.Projectiles;
            if (projectiles != null)
            {
                projectiles.PlayBurst(new Vector3(at.x, 0f, at.z), DustRadius, burst ? projectiles.Vfx.Mine : projectiles.Vfx.Death, burst ? Earth : Dust);
            }
        }

        private void Update()
        {
            // In a focus moment the rocks move on the moment's clock too.
            FocusDirector focus = _context.Focus;
            float dt = focus != null && focus.IsActive ? focus.DeltaTime : Time.deltaTime;
            float telegraph = 0f;
            TickSettle(dt);
            float burst = _settling != null ? CooledGlow : 0f;
            for (int i = 0; i < _rocks.Count; i++)
            {
                Rock rock = _rocks[i];
                if (rock.State == State.Dormant)
                {
                    continue;
                }

                rock.Age += dt;
                if (rock.Age >= rock.Seconds && rock.Cameo)
                {
                    Settle(rock);
                    burst = Mathf.Max(burst, CooledGlow);
                }
                else if (rock.Age >= rock.Seconds)
                {
                    Wear(rock, State.Dormant);
                }
                else if (rock.State == State.Telegraph)
                {
                    telegraph = Mathf.Max(telegraph, Mathf.Lerp(TelegraphLow, TelegraphHigh, 0.5f + 0.5f * Mathf.Sin(rock.Age * TelegraphPulse)));
                }
                else
                {
                    burst = Mathf.Max(burst, Mathf.Lerp(BurstGlow, CooledGlow, rock.Age / CoolSeconds));
                }
            }

            Light(State.Dormant, DormantGlow);
            Light(State.Telegraph, telegraph);
            Light(State.Burst, burst);
            if (_behind != null)
            {
                _behindMaterial.SetColor(EmissionColorId, _emissions[(int)State.Burst] * burst);
            }

            if (_beaconMaterial != null)
            {
                _beaconPhase += dt * BeaconPulse;
                _beaconMaterial.SetColor(EmissionColorId, _beaconEmission * (1f + BeaconDepth * Mathf.Sin(_beaconPhase)));
            }

            TickCameo(dt);
        }

        private void TickCameo(float dt)
        {
            if (_cameoBody == null)
            {
                return;
            }

            // Skipped, or its moment ended early: gone before the game goes on.
            if (_cameoScene != null && !_cameoScene.IsActive)
            {
                HideCameo();
                return;
            }

            if (_cameoWay != null)
            {
                TickRise(dt);
                return;
            }

            _cameoAge += dt;
            if (!_cameoRoared && !_cameoSinking && _cameoAge >= CameoRise)
            {
                _cameoRoared = true;
                _cameoBody.GetComponent<CreatureDisplay>().Play(ModelClipRole.Roar);
                TellCameoRoar();
            }

            if (!_cameoSinking && _cameoAge >= CameoRise + _cameoStand)
            {
                DiveCameo();
            }

            float under = _cameoSinking ? Mathf.Clamp01(_cameoAge / CameoSink) : 1f - Mathf.Clamp01(_cameoAge / CameoRise);
            _cameoBody.position = _cameoGround + Vector3.down * (_cameoDepth * under);
            if (_cameoSinking && under >= 1f)
            {
                HideCameo();
            }
        }

        private void TickRise(float dt)
        {
            if (!_cameoRising && _cameoScene.Stage != FocusTimeline.Stage.Showing)
            {
                // Skipped while the rock still heaved: it lies down, and nothing comes up as the camera leaves.
                DropCameo();
                return;
            }

            _cameoAge += dt;
            if (_cameoSinking)
            {
                SinkRise();
                return;
            }

            if (_cameoAge < _cameoWay.HeaveSeconds)
            {
                return;
            }

            if (!_cameoRising)
            {
                BreakCameoRock();
            }

            PoseRise();
            _cameoBody.position = _cameoGround + Vector3.down * (_cameoDepth * _cameoWay.UnderAt(_cameoAge));
            if (_cameoAge >= _cameoWay.StandEnd(_cameoStand))
            {
                DiveCameo();
            }
        }

        // Its rise, the roar once it stands, and back to the reared-up pose while the roar still has its full weight.
        private void PoseRise()
        {
            if (!_cameoWay.RoarsAt(_cameoAge))
            {
                _cameoDisplay.Pose(ModelClipRole.SurfaceThrow, _cameoWay.PoseAt(_cameoAge));
            }
            else if (!_cameoRoared)
            {
                _cameoRoared = true;
                _cameoDisplay.Play(ModelClipRole.Roar, _cameoWay.RoarFrom);
                TellCameoRoar();
            }
        }

        // The cameo's body is a display, not a creature: its roar is told with the boss it shows (ruling 197).
        private void TellCameoRoar() => _context.BossRoared.Raise(new BossRoar(_cameoBoss, _cameoBody.transform.position));

        // Its rise played back, and down: its first pose alone still stands above the ground.
        private void SinkRise()
        {
            float share = _cameoWay.SunkAt(_cameoAge);
            _cameoDisplay.Pose(ModelClipRole.SurfaceThrow, _cameoWay.ShowTo * (1f - share));
            _cameoBody.position = _cameoGround + Vector3.down * (_cameoDepth * share * share);
            if (share >= 1f)
            {
                HideCameo();
            }
        }

        private void DropCameo()
        {
            Wear(_cameoRock, State.Dormant);
            HideCameo();
        }

        private void Light(State state, float glow)
        {
            Material material = _materials[(int)state];
            if (material != null && material.HasProperty(EmissionColorId))
            {
                material.SetColor(EmissionColorId, _emissions[(int)state] * glow);
            }
        }
    }
}
