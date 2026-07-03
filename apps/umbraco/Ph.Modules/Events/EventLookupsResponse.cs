namespace Ph.Modules.Events
{
    public class EventLookupsResponse
    {
        /// <summary>
        /// Gets the event locations
        /// </summary>
        public Dictionary<string, string> Locations { get; internal set; } = [];

        /// <summary>
        /// Gets the event types
        /// </summary>
        public Dictionary<string, string> Types { get; set; } = [];

        /// <summary>
        /// Gets the event categories
        /// </summary>
        public Dictionary<string, string> Categories { get; set; } = [];

        /// <summary>
        /// Gets the event dates
        /// </summary>
        public Dictionary<string, string> Dates { get; set; } = [];
    }
}