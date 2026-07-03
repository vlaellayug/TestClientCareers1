using System.Diagnostics.CodeAnalysis;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Model for returning a typed datum response
    /// </summary>
    /// <typeparam name="T">The type of the datum being returned</typeparam>
    public sealed class DatumResponse<T>
    {
        /// <summary>
        /// The model returned
        /// </summary>
        public T? Model { get; set; }

        /// <summary>
        /// Whether there is any data
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Model))]
        public bool HasData => this.Model != null;

        /// <summary>
        /// Any alerts that are typically set if there's an issue
        /// </summary>
        public List<AlertModel> Alerts { get; } = [];

        /// <summary>
        /// If the response is returned from a cache then this will be true; otherwise it is false
        /// </summary>
        public bool CacheHit { get; set; }
    }
}
