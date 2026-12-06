using Game.Combat;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The damage of the films on the creatures (the Acid Sprayer's), shown as numbers in an acid colour that rise off
    /// them: one a creature about every second, never one a pulse, and never more than <see cref="Places"/> at once,
    /// the biggest creatures and the bosses first (<see cref="FilmTally{T}"/>). The film's damage hardly shows on a big
    /// creature's bar, and these are the game's only floating damage numbers. Everything is made once and reused.
    /// </summary>
    public sealed class FilmNumbersView : MonoBehaviour
    {
        /// <summary>Numbers that may show at once.</summary>
        public const int Places = 12;

        private const int Followed = 160;
        private const float WindowSeconds = 1f;
        private const float ShowSeconds = 1.1f;
        private const float LeastShown = 1f;
        private const float Rise = 1.1f;
        private const float PopSeconds = 0.12f;
        private const float FadeFrom = 0.6f;
        private const int FontSize = 56;
        private const float SmallText = 0.085f;
        private const float BigText = 0.16f;
        // The weight at which a number has its full size: a heavy creature; bosses are always over it.
        private const float FullSizeHealth = 1200f;
        private const float BossWeight = 1000000f;
        private const float HeadRoom = 0.35f;
        private const float ShadowOffset = 0.03f;
        private const float SpreadCells = 0.35f;
        private const float PatchRadius = 1.1f;
        private const int CachedNumbers = 1000;
        private static readonly Color Acid = new Color(0.8f, 1f, 0.22f);
        private static readonly Color Shadow = new Color(0.04f, 0.09f, 0f);
        private static string[] _numbers;

        private sealed class Number
        {
            public Transform Root;
            public TextMesh Text;
            public TextMesh Back;
            public Vector3 From;
            public Vector3 Feet;
            public float Size;
            public float Age = float.PositiveInfinity;
        }

        private readonly FilmTally<Enemy> _tally = new FilmTally<Enemy>(WindowSeconds, LeastShown, Followed, Places);
        private readonly Number[] _shown = new Number[Places];
        private LevelContext _context;
        private Transform _camera;
        private int _side = 1;

        /// <summary>How many numbers were shown in this level, for probes.</summary>
        public int Count { get; private set; }

        /// <summary>The last number shown, for probes.</summary>
        public string Last { get; private set; } = string.Empty;

        public void Initialize(LevelContext context, Camera camera, Font font)
        {
            _context = context;
            _camera = camera.transform;
            for (int i = 0; i < Places; i++)
            {
                _shown[i] = Build(font);
            }

            _tally.Shown += OnShown;
            context.EnemySpawned.Subscribe(OnSpawned);
        }

        private void OnDestroy() => _context?.EnemySpawned.Unsubscribe(OnSpawned);

        private Number Build(Font font)
        {
            var number = new Number { Root = new GameObject("FilmNumber").transform };
            number.Root.SetParent(transform, false);
            number.Back = Text(number.Root, font, Shadow);
            number.Back.transform.localPosition = new Vector3(ShadowOffset, -ShadowOffset, ShadowOffset);
            number.Text = Text(number.Root, font, Acid);
            number.Root.gameObject.SetActive(false);
            return number;
        }

        private static TextMesh Text(Transform parent, Font font, Color colour)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = FontSize;
            text.characterSize = 1f;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = colour;
            var shown = go.GetComponent<MeshRenderer>();
            shown.sharedMaterial = font.material;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return text;
        }

        // A pooled creature comes by again every time it is sent out: it is listened to once.
        private void OnSpawned(Enemy enemy)
        {
            enemy.FilmHurt -= OnFilmHurt;
            enemy.FilmHurt += OnFilmHurt;
            enemy.Deactivated -= OnDeactivated;
            enemy.Deactivated += OnDeactivated;
        }

        private void OnFilmHurt(Enemy enemy, float dealt)
        {
            // The pulse that kills has already taken it off the field: its sum is shown, and nothing starts a new one.
            if (enemy.IsAlive)
            {
                _tally.Add(enemy, dealt, WeightOf(enemy));
            }
        }

        private void OnDeactivated(Enemy enemy) => _tally.Remove(enemy, ShowSeconds);

        private static float WeightOf(Enemy enemy) => enemy.Health.Max + enemy.Health.ArmorMax + (enemy.Definition.IsBoss ? BossWeight : 0f);

        private void OnShown(Enemy enemy, float sum, float weight, int place)
        {
            if (weight < BossWeight && IsTakenAt(enemy.Position))
            {
                return;
            }

            Number number = _shown[place];
            EnemyDefinition definition = enemy.Definition;
            number.Feet = enemy.Position;
            float height = definition.Art != null ? definition.Art.Height * definition.Art.Scale * definition.Scale : definition.Scale;
            // To the left and the right in turn, so a creature's numbers do not stack on each other.
            _side = -_side;
            number.From = enemy.Position + Vector3.up * (height + HeadRoom) + _camera.right * (SpreadCells * _side);
            number.Size = Mathf.Lerp(SmallText, BigText, Mathf.Sqrt(Mathf.Clamp01(weight / FullSizeHealth)));
            number.Age = 0f;
            Last = NumberText(Mathf.RoundToInt(sum));
            number.Text.text = Last;
            number.Back.text = Last;
            number.Root.gameObject.SetActive(true);
            Count++;
            Pose(number);
        }

        // In a packed crowd the numbers would print over each other and hide the creatures: one number a patch of ground.
        private bool IsTakenAt(Vector3 feet)
        {
            for (int i = 0; i < Places; i++)
            {
                Number other = _shown[i];
                if (other.Age < ShowSeconds && (other.Feet - feet).sqrMagnitude < PatchRadius * PatchRadius)
                {
                    return true;
                }
            }

            return false;
        }

        // The usual numbers are written once and kept, so showing them makes no garbage.
        private static string NumberText(int value)
        {
            if (value >= CachedNumbers)
            {
                return "-" + value;
            }

            _numbers ??= new string[CachedNumbers];
            return _numbers[value] ??= "-" + value;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _tally.Tick(dt, ShowSeconds);
            for (int i = 0; i < Places; i++)
            {
                Number number = _shown[i];
                if (number.Age >= ShowSeconds)
                {
                    continue;
                }

                number.Age += dt;
                if (number.Age >= ShowSeconds)
                {
                    number.Root.gameObject.SetActive(false);
                    continue;
                }

                Pose(number);
            }
        }

        // It pops up, rises and shrinks away; its colour never changes, so its mesh is built once.
        private void Pose(Number number)
        {
            float t = number.Age / ShowSeconds;
            float grow = Mathf.Clamp01(number.Age / PopSeconds);
            float fade = t < FadeFrom ? 1f : 1f - (t - FadeFrom) / (1f - FadeFrom);
            number.Root.SetPositionAndRotation(number.From + Vector3.up * (Rise * t), _camera.rotation);
            number.Root.localScale = Vector3.one * (number.Size * grow * fade);
        }
    }
}
