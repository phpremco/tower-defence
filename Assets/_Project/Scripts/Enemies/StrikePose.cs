using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Round 88p, view only: the body of a creature that strikes a gun, laid over the pose it already has. Three
    /// beats from <see cref="EnemyBraceView"/>: it pulls back from its target and rears, coils or crouches by its
    /// <see cref="StrikeStyle"/>; it holds, trembling; it goes out at the gun (a volley kicks back instead) and swings
    /// to rest. Distances are shares of the body's length, so a boss moves as far for its size as a small walker.
    /// </summary>
    public readonly struct StrikePose
    {
        // A flyer has no ground to push off: it climbs and rears its nose on top of its style.
        private const float FlyerLift = 0.22f;
        private const float FlyerPitch = -14f;
        private const float SquashSpread = 0.5f;

        private static readonly StrikePose[] Styles =
        {
            // Lunge: back on its haunches, nose up, then out and down.
            new StrikePose(pullBack: 0.24f, reach: 0.34f, pullPitch: -16f, strikePitch: 13f, pullYaw: 0f, strikeYaw: 0f, pullRoll: 0f, pullLift: 0.05f, crouch: 0.1f, spread: 0.06f, squash: 0.08f, tremble: 0.012f),
            // Slam: rears up high and comes down flat.
            new StrikePose(pullBack: 0.16f, reach: 0.3f, pullPitch: -38f, strikePitch: 20f, pullYaw: 0f, strikeYaw: 0f, pullRoll: 0f, pullLift: 0.3f, crouch: 0f, spread: 0f, squash: 0.22f, tremble: 0.014f),
            // Lash: coils to one side and whips through to the other.
            new StrikePose(pullBack: 0.12f, reach: 0.18f, pullPitch: -10f, strikePitch: 6f, pullYaw: 44f, strikeYaw: -62f, pullRoll: 18f, pullLift: 0.1f, crouch: 0f, spread: 0f, squash: 0f, tremble: 0.01f),
            // Volley: crouches low and wide, bristling; the shot kicks it back and up.
            new StrikePose(pullBack: 0.1f, reach: -0.18f, pullPitch: 9f, strikePitch: -18f, pullYaw: 0f, strikeYaw: 0f, pullRoll: 0f, pullLift: 0f, crouch: 0.3f, spread: 0.2f, squash: 0f, tremble: 0.03f),
        };

        private readonly float _pullBack;
        private readonly float _reach;
        private readonly float _pullPitch;
        private readonly float _strikePitch;
        private readonly float _pullYaw;
        private readonly float _strikeYaw;
        private readonly float _pullRoll;
        private readonly float _pullLift;
        private readonly float _crouch;
        private readonly float _spread;
        private readonly float _squash;
        private readonly float _tremble;

        private StrikePose(float pullBack, float reach, float pullPitch, float strikePitch, float pullYaw, float strikeYaw, float pullRoll, float pullLift, float crouch, float spread, float squash, float tremble)
        {
            _pullBack = pullBack;
            _reach = reach;
            _pullPitch = pullPitch;
            _strikePitch = strikePitch;
            _pullYaw = pullYaw;
            _strikeYaw = strikeYaw;
            _pullRoll = pullRoll;
            _pullLift = pullLift;
            _crouch = crouch;
            _spread = spread;
            _squash = squash;
            _tremble = tremble;
        }

        public static StrikePose For(StrikeStyle style) => Styles[Mathf.Clamp((int)style, 0, Styles.Length - 1)];

        /// <summary>How far the body is from its rest place along the line to its target, in body lengths.</summary>
        public float Along(float pull, float lunge) => lunge * _reach - pull * _pullBack;

        /// <summary>
        /// Lays the beats over <paramref name="body"/>: <paramref name="side"/> is the hand a lash coils to (+1 or -1),
        /// <paramref name="length"/> the body's length in the world.
        /// </summary>
        public void Apply(Transform body, EnemyBraceView brace, float length, bool flyer, float side)
        {
            float pull = brace.Pull;
            float lunge = brace.Lunge;
            float struck = Mathf.Max(0f, lunge);
            Vector3 towards = brace.Towards;
            Vector3 across = Vector3.Cross(Vector3.up, towards);
            float lift = pull * (_pullLift + (flyer ? FlyerLift : 0f));
            body.position += towards * (Along(pull, lunge) * length) + Vector3.up * (lift * length) + across * (brace.Tremble * _tremble * length);
            float pitch = pull * (_pullPitch + (flyer ? FlyerPitch : 0f)) + lunge * _strikePitch;
            body.rotation *= Quaternion.Euler(pitch, (pull * _pullYaw + lunge * _strikeYaw) * side, pull * _pullRoll * side);
            Vector3 scale = body.localScale;
            float wide = 1f + pull * _spread + struck * _squash * SquashSpread;
            body.localScale = new Vector3(scale.x * wide, scale.y * (1f - pull * _crouch - struck * _squash), scale.z * wide);
        }
    }
}
