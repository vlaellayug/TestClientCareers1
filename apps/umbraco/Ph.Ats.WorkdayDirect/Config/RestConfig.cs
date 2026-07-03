namespace Ph.Ats.WorkdayDirect.Config
{
    public sealed class RestConfig
    {
        /// <summary>Map of API family to version number (no 'v' prefix). E.g. { "person": "4" }</summary>
        public Dictionary<string, string> Services { get; set; } = new();
    }
}
