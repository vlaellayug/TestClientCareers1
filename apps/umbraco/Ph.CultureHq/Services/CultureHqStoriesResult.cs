using Ph.ContentApi.Contracts.Models.CultureHq;
using Ph.CultureHq.Models;

namespace Ph.CultureHq.Services
{
    /// <summary>
    /// The result of an Approved Stories API call: a typed outcome plus, on success, the
    /// mapped snapshot stories and pagination metadata.
    /// </summary>
    public sealed class CultureHqStoriesResult
    {
        /// <summary>
        /// Gets the typed outcome of the call.
        /// </summary>
        public CultureHqOutcome Outcome { get; init; }

        /// <summary>
        /// Gets whether the call succeeded.
        /// </summary>
        public bool Success => Outcome == CultureHqOutcome.Ok;

        /// <summary>
        /// Gets the mapped stories (empty unless <see cref="Success"/>).
        /// </summary>
        public IReadOnlyList<Story> Stories { get; init; } = [];

        /// <summary>
        /// Gets the pagination metadata (null on failure).
        /// </summary>
        public PaginationDto? Pagination { get; init; }

        /// <summary>
        /// Gets a human-readable message for surfacing to the editor on failure.
        /// </summary>
        public string? Message { get; init; }

        public static CultureHqStoriesResult Ok(IReadOnlyList<Story> stories, PaginationDto pagination) =>
            new() { Outcome = CultureHqOutcome.Ok, Stories = stories, Pagination = pagination };

        public static CultureHqStoriesResult Failure(CultureHqOutcome outcome, string? message) =>
            new() { Outcome = outcome, Message = message };
    }
}
