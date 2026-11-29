using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The surfacing rocks of a level a burrowing boss may come up on (S5 3.8, decision D6; Drillhead Prime), view
    /// only: a plate of slabs with glowing seams on every one of the level's <see cref="LevelDefinition.BurrowSpots"/>
    /// from wave 1, survey stakes round it, and hazard beacons round the colony rig. A spot that is announced heaves
    /// and pulses until the boss breaks out of it, then lies burst open while it cools. The level's cameo (the boss
    /// shows itself once, long before its fight) is played here too: its body rises out of the burst rock, stands for
    /// the cameo's seconds and sinks again. The pieces are landmarks of the level's environment set; a level without
    /// spots, or a set without the pieces, gets nothing.
    /// </summary>
    public sealed class BurrowSpotView : MonoBehaviour
    {
        public const string DormantName = "SurfaceRock_Dormant";
        public const string TelegraphName = "SurfaceRock_Telegraph";
        public const string BurstName = "SurfaceRock_Burst";
        public const string StakeName = "SurveyStake";
        public const string BeaconName = "RigBeacon";

        // The rocks lie on the road: flat while dormant so the creatures walk over them, and no wider than the road.
        private static readonly Vector3 DormantScale = new Vector3(0.8f, 0.35f, 0.8f);
        private static readonly Vector3 TelegraphScale = new Vector3(0.85f, 0.8f, 0.85f);
        private static readonly Vector3 BurstScale = new Vector3(0.75f, 0.8f, 0.75f);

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
        private const float CameoRise = 0.7f;
        private const float CameoSink = 0.9f;
        private const float CameoKick = 0.8f;
        private const float RoadLift = 0.02f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");

        // S5 M6b: the cameo's body at rest was dark on Drillhead Prime's night ground (only the rock and the dust read):
        // a warm rim, its own glow lifted, and a pale ring of dust where it breaks the ground.
        private static readonly Color CameoRim = new Color(1f, 0.8f, 0.6f);
        private const float CameoRimStrength = 2.2f;
        private const float CameoGlow = 3f;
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
            public Vector3 At;
            public Transform Holder;
            public Transform Body;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public State State;
            public float Age;
            public float Seconds;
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
                Vector2Int cell = level.BurrowSpots[i];
                Vector3 at = level.Road.IsRoad(cell) ? level.Road.CentreOf(cell) : level.Grid.CellToWorld(cell);
                at.y = level.Terrain.HeightAt(cell) + RoadLift;
                _rocks.Add(BuildRock(at, i));
                if (stake != null)
                {
                    BuildStakes(level, stake, at, i, low);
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
            // Each rock is turned a little differently, so four of the same plate do not read as stamped.
            rock.Holder.SetPositionAndRotation(at, Quaternion.Euler(0f, index * 77f, 0f));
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
                // A stake stands beside the road, never on it and never in the pit.
                if (!level.Grid.Contains(cell) || level.Road.IsRoad(cell) || level.Terrain.IsLiquid(cell))
                {
                    continue;
                }

                at.y = level.Terrain.HeightAt(cell);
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

        /// <summary>The boss broke out at this point: the nearest spot lies burst open and cools.</summary>
        public void Surface(Vector3 at)
        {
            Rock rock = Nearest(at);
            if (rock == null)
            {
                return;
            }

            Wear(rock, State.Burst);
            rock.Seconds = BurstSeconds;
            DustAt(rock.At, true);
        }

        /// <summary>The cameo: the boss's body rises out of the spot at this point and stands there.</summary>
        public void ShowCameo(Vector3 at, EnemyDefinition boss, Vector3 facing)
        {
            Rock rock = Nearest(at);
            if (rock == null || boss == null || boss.Art == null)
            {
                return;
            }

            Surface(rock.At);
            HideCameo();
            _cameoBody = CreatureDisplay.Build(transform, boss);
            LiftCameo(_cameoBody);
            _cameoDepth = Mathf.Max(1f, boss.Art.Height * boss.Scale * boss.Art.Scale);
            // A displayed creature faces -Z (CreatureDisplay).
            _cameoGround = rock.At;
            _cameoBody.SetPositionAndRotation(rock.At + Vector3.down * _cameoDepth, Quaternion.LookRotation(-facing, Vector3.up));
            _cameoAge = 0f;
            _cameoSinking = false;
            _context.BossImpact.Raise(CameoKick);
            ProjectilePool projectiles = _context.Projectiles;
            if (projectiles != null)
            {
                projectiles.PlayBurst(new Vector3(rock.At.x, 0f, rock.At.z), CameoDustRadius, projectiles.Vfx.Death, CameoDust);
            }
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
            if (_cameoBody != null && !_cameoSinking)
            {
                _cameoSinking = true;
                _cameoAge = 0f;
                DustAt(_cameoGround, false);
            }
        }

        private void HideCameo()
        {
            if (_cameoBody != null)
            {
                Destroy(_cameoBody.gameObject);
                _cameoBody = null;
            }
        }

        private Rock Nearest(Vector3 at)
        {
            Rock best = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < _rocks.Count; i++)
            {
                Vector3 offset = _rocks[i].At - at;
                offset.y = 0f;
                if (offset.sqrMagnitude < bestDistance)
                {
                    bestDistance = offset.sqrMagnitude;
                    best = _rocks[i];
                }
            }

            return best;
        }

        private void Wear(Rock rock, State state)
        {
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
            float dt = Time.deltaTime;
            float telegraph = 0f;
            float burst = 0f;
            for (int i = 0; i < _rocks.Count; i++)
            {
                Rock rock = _rocks[i];
                if (rock.State == State.Dormant)
                {
                    continue;
                }

                rock.Age += dt;
                if (rock.Age >= rock.Seconds)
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

            _cameoAge += dt;
            float under = _cameoSinking ? Mathf.Clamp01(_cameoAge / CameoSink) : 1f - Mathf.Clamp01(_cameoAge / CameoRise);
            _cameoBody.position = _cameoGround + Vector3.down * (_cameoDepth * under);
            if (_cameoSinking && under >= 1f)
            {
                HideCameo();
            }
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
