using System.Collections.Generic;
using Game.Levels;
using Game.UI;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round B2: what the focus moment's HUD looked like at the end of every frame, after the LateUpdates (the focus
    /// director takes and gives back the hold in its LateUpdate). Read from <see cref="FocusMomentView"/>'s own fields.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    internal sealed class HudFrameLog : MonoBehaviour
    {
        public struct Entry
        {
            public bool Focus;
            public bool Sheet;
            public float TopBar;
            public float BottomBar;
            public float MaxHudAlpha;
            public int HudGroups;
        }

        public List<Entry> Frames { get; } = new List<Entry>(4096);
        public LevelContext Context { get; set; }
        public GameObject Sheet { get; set; }
        public RectTransform Top { get; set; }
        public RectTransform Bottom { get; set; }
        public List<CanvasGroup> Hud { get; set; }

        private void LateUpdate()
        {
            float alpha = 0f;
            for (int i = 0; i < Hud.Count; i++)
            {
                alpha = Hud[i] != null ? Mathf.Max(alpha, Hud[i].alpha) : alpha;
            }

            Frames.Add(new Entry
            {
                Focus = Context.FocusActive,
                Sheet = Sheet.activeSelf,
                TopBar = Top.anchoredPosition.y,
                BottomBar = Bottom.anchoredPosition.y,
                MaxHudAlpha = alpha,
                HudGroups = Hud.Count,
            });
        }
    }
}
