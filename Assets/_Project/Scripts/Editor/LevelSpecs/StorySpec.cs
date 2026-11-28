namespace Game.Editor
{
    /// <summary>
    /// A story trigger as a level spec writes it, resolved by the generator into the S1 <c>StoryTrigger</c>. Names instead
    /// of engine enums keep the spec pure: <see cref="Kind"/> and <see cref="Repeat"/> are <c>StoryTriggerKind</c> and
    /// <c>StoryRepeat</c> names, the dialogue and enemy are asset names. A name that resolves to nothing fails the step.
    /// </summary>
    public sealed class StorySpec
    {
        public string Kind = "LevelStart";
        public int Wave;
        public string Enemy;

        /// <summary>FirstUse: the path object id (asset name) whose first placement starts the dialogue.</summary>
        public string PathObject;
        /// <summary>
        /// Specs v2, RouteChanged: the road (as <see cref="RouteScheduleSpec.Road"/> numbers it) whose opening or
        /// closing starts the dialogue, on whatever wave that is on the difficulty played. A row on a fixed wave
        /// speaks at the wrong moment where the change is per difficulty (Ember Shelf: wave 17, and 13 on Hard).
        /// TODO(unity): StoryTriggerKind.RouteChanged does not exist yet; the story listener hears RouteSchedule.
        /// </summary>
        public int Road = -1;
        public string Dialogue = string.Empty;
        public string Repeat = "OncePerSave";
    }
}
