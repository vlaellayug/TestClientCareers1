using System.Diagnostics.CodeAnalysis;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Represents a service that can map locaiton data
    /// </summary>
    public interface ILocationMapperService
    {
        /// <summary>
        /// Attempts to get the US state name from the two character state code eg. NY => New York
        /// </summary>
        /// <param name="code">The two character state code</param>
        /// <param name="state">The state name</param>
        /// <returns>True if the code maps to a state; otherwise false</returns>
        bool TryGetStateFromCode(string code, [NotNullWhen(true)] out string? state);
    }
}