namespace Ph.BasePackage.Models
{
    /// <summary>
    /// The priority with which a resource should be fetched. 
    /// </summary>
    /// <remarks>
    /// <see cref="https://web.dev/priority-hints/"/>
    /// </remarks>
    public enum FetchPriority
    {
        /// <summary>
        /// The default - uses browser's default behaviour
        /// </summary>
        Auto,

        /// <summary>
        /// You consider the resource a high priority and want the browser to prioritize it as long as the browser's heuristics don't prevent that from happening
        /// </summary>
        High,

        /// <summary>
        /// You consider the resource a low priority and want the browser to deprioritize it if it's heuristics permit.
        /// </summary>
        Low
    }
}
