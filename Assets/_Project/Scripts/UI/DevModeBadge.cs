using Game.Core;
using Game.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>The line that says developer mode is on, so a test is never judged with the wrong upgrades in mind.</summary>
    public static class DevModeBadge
    {
        private const int Size = 24;
        private static readonly Vector2 Box = new Vector2(620f, 36f);
        private static readonly Color Tint = new Color(1f, 0.82f, 0.3f);

        /// <summary>Adds the line when developer mode is on; does nothing otherwise.</summary>
        public static void AddIfOn(RectTransform parent, Vector2 anchor, Vector2 offset, TextAnchor alignment)
        {
            if (ExpectedPlayerKit.IsOn)
            {
                Add(parent, anchor, offset, alignment);
            }
        }

        private static void Add(RectTransform parent, Vector2 anchor, Vector2 offset, TextAnchor alignment)
        {
            Text text = UiKit.CreateFixedText(parent, Loc.Get("dev.badge"), Size, alignment, anchor, offset, Box);
            text.name = "DevModeBadge";
            text.color = Tint;
            text.raycastTarget = false;
        }
    }
}
