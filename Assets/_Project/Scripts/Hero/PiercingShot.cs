using UnityEngine;

namespace Game.Hero
{
    /// <summary>
    /// Crysium Rounds (STORY.md, Ashen Reach level 5): where a pistol shot goes on after the creature it was aimed at. The
    /// shot flies from the hero through its target in a straight line on the ground plane; a creature counts as behind
    /// the target when it stands past it on that line and no further beside it than the line's half width. Pure, so the
    /// rule is tested without a scene.
    /// </summary>
    public static class PiercingShot
    {
        // A target this close to the hero gives the shot no direction to go on in.
        private const float MinAimDistance = 0.0001f;

        /// <summary>
        /// True when <paramref name="point"/> stands behind <paramref name="aim"/> as seen from <paramref name="origin"/>,
        /// within <paramref name="halfWidth"/> of the line of fire; <paramref name="beyond"/> is how far past the aimed
        /// creature it stands along that line (the nearest behind is hit first). Height is ignored, as the targeting does.
        /// </summary>
        public static bool Behind(Vector3 origin, Vector3 aim, Vector3 point, float halfWidth, out float beyond)
        {
            beyond = 0f;
            var line = new Vector2(aim.x - origin.x, aim.z - origin.z);
            float length = line.magnitude;
            if (length < MinAimDistance)
            {
                return false;
            }

            Vector2 direction = line / length;
            var offset = new Vector2(point.x - origin.x, point.z - origin.z);
            float along = Vector2.Dot(offset, direction);
            float aside = Mathf.Abs(direction.x * offset.y - direction.y * offset.x);
            beyond = along - length;
            return beyond > 0f && aside <= halfWidth;
        }
    }
}
