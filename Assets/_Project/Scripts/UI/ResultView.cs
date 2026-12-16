using System.Collections;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// What the player sees when a level ends: a victory or defeat panel with the stars earned, the rewards and
    /// any new weapon. Nothing happens until the player chooses: upgrades, play again or back to the map.
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        private const float PanelWidth = 1180f;
        private const float PanelHeight = 860f;
        private const float StarSize = 130f;
        private const float StarGap = 20f;
        private const float StarRevealSeconds = 0.45f;
        private const float PopSeconds = 0.3f;
        private const float PreviewSize = 230f;
        private const int UnlockLineSize = 30;
        private const float ButtonWidth = 340f;
        private const float DefeatDelaySeconds = 3.2f;

        /// <summary>Seconds (real time) over which the field winds down to a stop once the result panel is up.</summary>
        private const float FreezeSeconds = 0.5f;
        // Text keeps this far from the panel edges, and the panel this far from the safe area edges.
        private const float TextInset = 60f;
        private const float SafeMargin = 24f;
        private const float RewardTop = -400f;
        private const float RewardHeight = 100f;
        // Without a weapon below it the reward text may use the room down to the buttons.
        private const float RewardHeightAlone = 200f;
        private const int RewardMinSize = 20;
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.7f);
        private static readonly Color VictoryTint = new Color(0.12f, 0.26f, 0.5f, 0.98f);
        private static readonly Color DefeatTint = new Color(0.4f, 0.12f, 0.14f, 0.98f);
        private static readonly Color StarOn = new Color(1f, 0.85f, 0.25f);
        private static readonly Color StarOff = new Color(0.15f, 0.18f, 0.27f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        private static readonly Color Muted = new Color(0.75f, 0.82f, 0.95f);

        private LevelContext _context;
        private RectTransform _safeRoot;
        private FitInsideParent _fit;
        private GameObject _root;
        private bool _shown;
        private bool _waiting;
        private GameObject _lastFocus;
        // Game time until which a victory waits for a fallen boss's end (BossDefinition.ResultHoldSeconds).
        private float _holdUntil;

        public void Initialize(LevelContext context, RectTransform safeRoot)
        {
            _context = context;
            _safeRoot = safeRoot;
            _context.Changed.Subscribe(Refresh);
            _context.EnemyKilled.Subscribe(OnKilled);
        }

        private void OnDestroy()
        {
            _context?.Changed.Unsubscribe(Refresh);
            _context?.EnemyKilled.Unsubscribe(OnKilled);
        }

        private void Refresh()
        {
            // A victory dialogue plays first; the story raises Changed again once it is done.
            if (_shown || _waiting || _context.Outcome == LevelOutcome.Running || _context.Result == null || _context.StoryBusy)
            {
                return;
            }

            // A defeat first shows the base going up before the panel covers it.
            if (!_context.Result.Won)
            {
                _waiting = true;
                Time.timeScale = 1f;
                StartCoroutine(ShowAfter(DefeatDelaySeconds));
                return;
            }

            // A boss whose end is a sight of its own (the Sealed One's white Release) plays it before the panel covers it.
            if (Time.time < _holdUntil)
            {
                _waiting = true;
                StartCoroutine(RefreshAfterHold());
                return;
            }

            Show();
        }

        // The result panel is the end of the level: a mouse click beside its buttons must not leave a gamepad with nothing
        // to move from.
        private void Update()
        {
            if (_root != null && _root.activeInHierarchy)
            {
                UiKit.KeepFocus(ref _lastFocus);
            }
        }

        private void OnKilled(Enemy enemy)
        {
            BossDefinition boss = enemy.Definition.Boss;
            if (boss != null && boss.ResultHoldSeconds > 0f)
            {
                _holdUntil = Mathf.Max(_holdUntil, Time.time + boss.ResultHoldSeconds);
            }
        }

        // In game time, so a paused game holds it too; the story may have started meanwhile, so it asks again.
        private IEnumerator RefreshAfterHold()
        {
            while (Time.time < _holdUntil)
            {
                yield return null;
            }

            _waiting = false;
            Refresh();
        }

        private IEnumerator ShowAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Show();
        }

        private void Show()
        {
            _shown = true;
            StartCoroutine(Freeze());
            _root = Build(_context.Result);
            StartCoroutine(Reveal(_root.transform.GetChild(0) as RectTransform, _context.Result));
        }

        private GameObject Build(LevelResult result)
        {
            Image dim = UiKit.CreatePanel(_safeRoot, "ResultDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Dim);
            CoverScreen.Add(dim.rectTransform);
            dim.raycastTarget = true;

            Image panel = UiKit.CreatePanel(dim.rectTransform, "ResultPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, result.Won ? VictoryTint : DefeatTint);
            RectTransform rect = panel.rectTransform;
            rect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            _fit = FitInsideParent.Add(rect, SafeMargin);

            Text title = UiKit.CreateFixedText(rect, result.Won ? Loc.Get("result.victory") : Loc.Get("result.defeat"), 96, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(PanelWidth - 2f * TextInset, 120f));
            title.color = result.Won ? Gold : new Color(1f, 0.55f, 0.5f);

            string subtitle = $"{_context.Level.DisplayName}  -  {_context.Difficulty.DisplayName}";
            UiKit.CreateFixedText(rect, subtitle, 36, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(PanelWidth - 2f * TextInset, 50f)).color = Muted;

            Button first = result.Won ? BuildWin(rect, result) : BuildLoss(rect);
            BuildButtons(rect, result.Won);
            UiKit.Select(first);
            return dim.gameObject;
        }

        private Button BuildWin(RectTransform rect, LevelResult result)
        {
            BuildStars(rect, result.Stars);

            string rewards = result.PowerCurrency > 0
                ? Loc.Format("result.rewards_with_power", result.ResearchPoints, result.PowerCurrency)
                : Loc.Format("result.rewards", result.ResearchPoints);

            if (result.RewardsAlreadyEarned)
            {
                rewards = Loc.Get("result.rewards_earned_before");
            }

            string unlocks = UnlockLine(result);
            bool twoLines = result.RewardsAlreadyEarned || unlocks != null;
            if (unlocks != null)
            {
                rewards += "\n" + unlocks;
            }

            float rewardHeight = PicturedGun(result) == null ? RewardHeightAlone : RewardHeight;
            Text rewardText = UiKit.CreateFixedText(rect, rewards, twoLines ? UnlockLineSize : 40, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, RewardTop), new Vector2(PanelWidth - 2f * TextInset, rewardHeight));
            // Long notices wrap first and only then shrink, never below a size the display font still reads at.
            rewardText.resizeTextMinSize = Mathf.Min(rewardText.resizeTextMaxSize, RewardMinSize);
            rewardText.color = result.RewardsAlreadyEarned ? Muted : Color.white;

            if (PicturedGun(result) != null)
            {
                BuildNewWeapon(rect, result);
            }

            return null;
        }

        // The gun this win shows with a picture: the new weapon, or else the gun a new combination makes.
        private static TowerDefinition PicturedGun(LevelResult result) =>
            result.NewTower != null ? result.NewTower : result.NewRecipe != null ? result.NewRecipe.Result : null;

        // One line for the unlocks that have no picture of their own: new gadgets for the loadout and a commander perk.
        private string UnlockLine(LevelResult result)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (result.NewPathObjects.Length > 0)
            {
                var names = new string[result.NewPathObjects.Length];
                for (int i = 0; i < names.Length; i++)
                {
                    names[i] = result.NewPathObjects[i].DisplayName;
                }

                parts.Add(Loc.Format("result.new_gadgets", string.Join(", ", names)));
            }

            if (result.HeroPerk != null)
            {
                // The hero is named from data (the level's hero), never written into the screen.
                string hero = HeroNaming.Of(_context);
                parts.Add(Loc.Format("result.hero_learns", hero, result.HeroPerk.DisplayName));
            }

            // The picture is the weapon's when a level gives both, so the combination is named here.
            if (result.NewRecipe != null && result.NewTower != null)
            {
                parts.Add(Loc.Format("result.new_combination", result.NewRecipe.Result.DisplayName));
            }

            // The weapon panel shows the credit under its heading; without a weapon it closes this line.
            if (parts.Count > 0 && PicturedGun(result) == null && !string.IsNullOrEmpty(result.Credit))
            {
                parts.Add($"({result.Credit})");
            }

            return parts.Count > 0 ? string.Join("      ", parts) : null;
        }

        private static Button BuildLoss(RectTransform rect)
        {
            UiKit.CreateFixedText(rect, Loc.Get("result.base_fallen"), 40, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(PanelWidth - 2f * TextInset, 200f));
            return null;
        }

        private static void BuildStars(RectTransform rect, int earned)
        {
            var row = new GameObject("Stars", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(rect, false);
            row.anchorMin = new Vector2(0.5f, 1f);
            row.anchorMax = new Vector2(0.5f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -215f);
            row.sizeDelta = new Vector2(3 * StarSize + 2 * StarGap, StarSize);

            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("Star", typeof(RectTransform));
                go.transform.SetParent(row, false);
                var image = go.AddComponent<Image>();
                image.sprite = IconFactory.Get(IconType.Star);
                image.color = StarOff;
                image.raycastTarget = false;
                RectTransform starRect = image.rectTransform;
                starRect.anchorMin = new Vector2(0f, 0.5f);
                starRect.anchorMax = new Vector2(0f, 0.5f);
                starRect.pivot = new Vector2(0f, 0.5f);
                starRect.sizeDelta = new Vector2(StarSize, StarSize);
                starRect.anchoredPosition = new Vector2(i * (StarSize + StarGap), 0f);
                go.name = i < earned ? "StarEarned" : "StarEmpty";
            }
        }

        private void BuildNewWeapon(RectTransform rect, LevelResult result)
        {
            Image frame = UiKit.CreatePanel(rect, "WeaponFrame", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.1f, 0.2f, 1f));
            RectTransform frameRect = frame.rectTransform;
            frameRect.pivot = new Vector2(0f, 1f);
            frameRect.anchoredPosition = new Vector2(60f, -470f);
            frameRect.sizeDelta = new Vector2(PreviewSize, PreviewSize * 0.78f);

            ModelPreview preview = ModelPreview.Create(frameRect, new Vector2(PreviewSize, PreviewSize * 0.78f));
            preview.ShowTower(PicturedGun(result));

            string source = !string.IsNullOrEmpty(result.Credit) ? result.Credit
                : result.Source == UnlockSource.StolenAlienTech ? Loc.Get("result.source_alien_tech") : Loc.Get("result.source_home_intel");
            Text heading = UiKit.CreateFixedText(rect, result.NewTower != null ? Loc.Format("result.new_weapon", result.NewTower.DisplayName) : Loc.Format("result.new_combination", result.NewRecipe.Result.DisplayName), 44, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(60f + PreviewSize + 40f, -470f), new Vector2(PanelWidth - PreviewSize - 140f, 60f));
            heading.color = Gold;
            UiKit.CreateFixedText(rect, source, 30, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(60f + PreviewSize + 40f, -535f), new Vector2(PanelWidth - PreviewSize - 140f, 40f)).color = Muted;
            string told = Told(result);
            if (!string.IsNullOrEmpty(told))
            {
                // Room for three lines above the buttons, whatever the story says; the box shrinks the text if it must.
                Text story = UiKit.CreateFixedText(rect, told, 26, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(60f + PreviewSize + 40f, -580f), new Vector2(PanelWidth - PreviewSize - 140f, 130f));
                story.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        // A combination says first which two guns it takes and how, then how it was found.
        private static string Told(LevelResult result)
        {
            if (result.NewTower != null)
            {
                return result.Story;
            }

            string how = Loc.Format("result.combination_how", result.NewRecipe.First.DisplayName, result.NewRecipe.Second.DisplayName, result.NewRecipe.Result.DisplayName);
            return string.IsNullOrEmpty(result.Story) ? how : how + "\n" + result.Story;
        }

        private void BuildButtons(RectTransform rect, bool won)
        {
            var row = new GameObject("Buttons", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(rect, false);
            row.anchorMin = new Vector2(0.5f, 0f);
            row.anchorMax = new Vector2(0.5f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.anchoredPosition = new Vector2(0f, 30f);

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            var fitter = row.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // One order on victory and defeat, so the hands learn it; the focus starts on what this outcome most likely wants.
            Button again = AddButton(row, Loc.Get("result.play_again"), PlayAgain);
            Button upgrades = AddButton(row, Loc.Get("result.upgrades"), () => Go(SceneNames.Base));
            AddButton(row, Loc.Get("result.back_to_map"), () => Go(SceneNames.WorldMap));
            UiKit.Select(won ? upgrades : again);
        }

        private static Button AddButton(RectTransform row, string label, UnityEngine.Events.UnityAction action)
        {
            Button button = UiKit.CreateButton(row, label, action);
            Destroy(button.GetComponent<LayoutElement>());
            button.GetComponent<RectTransform>().sizeDelta = new Vector2(ButtonWidth, UiKit.ButtonHeight);
            return button;
        }

        // The panel pops in, then the earned stars light up one after another.
        private IEnumerator Reveal(RectTransform panel, LevelResult result)
        {
            float t = 0f;
            while (t < PopSeconds)
            {
                t += Time.unscaledDeltaTime;
                float eased = Mathf.SmoothStep(0.8f, 1f, Mathf.Clamp01(t / PopSeconds));
                panel.localScale = Vector3.one * (eased * _fit.Scale);
                yield return null;
            }

            panel.localScale = Vector3.one * _fit.Scale;
            if (!result.Won)
            {
                yield break;
            }

            Transform stars = panel.Find("Stars");
            for (int i = 0; i < result.Stars && stars != null; i++)
            {
                yield return new WaitForSecondsRealtime(StarRevealSeconds);
                Transform star = stars.GetChild(i);
                star.GetComponent<Image>().color = StarOn;
                star.localScale = Vector3.one * 1.35f;
                float settle = 0f;
                while (settle < 0.2f)
                {
                    settle += Time.unscaledDeltaTime;
                    star.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, settle / 0.2f);
                    yield return null;
                }
            }
        }

        // The level is decided and its panel is up: the field behind it stops (round 64, Remco: "right now it just keeps
        // living"). Creatures, towers, shots, drones and every timer run on game time, so stopping the clock stops them all;
        // it winds down over a moment instead of snapping. The panel itself, its stars and its buttons run on unscaled time.
        private static IEnumerator Freeze()
        {
            float from = Time.timeScale;
            float t = 0f;
            while (t < FreezeSeconds)
            {
                t += Time.unscaledDeltaTime;
                Time.timeScale = Mathf.Lerp(from, 0f, Mathf.SmoothStep(0f, 1f, t / FreezeSeconds));
                yield return null;
            }

            Time.timeScale = 0f;
        }

        private static void Go(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        // The clock stays stopped under the loading screen; the loader starts it again for the new level.
        private static void PlayAgain() => LevelLoader.Reload();
    }
}
