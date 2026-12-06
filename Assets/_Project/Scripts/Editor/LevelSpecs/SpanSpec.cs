using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// S5 M6 (Kestrel Drop): a span that carries a road over a ravine, written unmirrored as the map is. View only:
    /// the generator writes it into the level's <c>RoadSpan</c>s and <c>RouteSpanView</c> lays the pieces; a span on a
    /// road with a <see cref="RouteScheduleSpec"/> cracks before that road closes and falls when it does.
    /// </summary>
    public sealed class SpanSpec
    {
        /// <summary>The road: 0 the main road, 1 the second road (as <see cref="RouteScheduleSpec.Road"/>).</summary>
        public int Road;
        /// <summary>The first and the last cell of the road's centre line over the ravine.</summary>
        public Cell From;
        public Cell To;
        /// <summary>Landmarks of the level's environment set: standing, warned and fallen.</summary>
        public string Intact = "Span_Intact";
        public string Warned = "Span_Cracking";
        public string Fallen = "Span_Collapsed";
        /// <summary>Its fall is shown as a focus moment.</summary>
        public bool Focus;
    }
}
