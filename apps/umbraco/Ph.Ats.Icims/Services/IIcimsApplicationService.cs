using Ph.Ats.Icims.Models;

namespace Ph.Ats.Icims.Services
{
    /// <summary>
    /// iCIMS Easy Apply backend — orchestrates the four-step application transaction
    /// (identity lookup → create / failover lookup → resume PATCH → workflow POST)
    /// against the iCIMS REST API. Wraps OAuth, JSON serialisation and binary upload.
    /// </summary>
    public interface IIcimsApplicationService
    {
        /// <summary>
        /// Looks up an existing candidate by email. Returns <c>null</c> for a 404.
        /// Other non-success statuses surface as an <see cref="IcimsApplicationServiceException"/>.
        /// </summary>
        Task<IcimsCandidateRef?> GetPersonByEmailAsync(string email, CancellationToken ct);

        /// <summary>
        /// Creates a new candidate person profile via <c>POST /people</c>. The
        /// returned <see cref="IcimsCandidateRef"/> carries the id parsed out of
        /// the <c>Location</c> response header. Throws
        /// <see cref="IcimsDuplicateEmailException"/> when iCIMS rejects the create
        /// because the email already exists.
        /// </summary>
        Task<IcimsCandidateRef> CreatePersonAsync(IcimsPersonPayload payload, CancellationToken ct);

        /// <summary>
        /// PATCHes the candidate's resume binary via
        /// <c>PATCH /people/{personId}/fields/resume/binary</c>. Asserts a 204 response.
        /// </summary>
        Task UploadResumeAsync(long personId, IcimsResumeFile file, CancellationToken ct);

        /// <summary>
        /// Creates the recruiting workflow entry tying the candidate to the requisition.
        /// Returns the workflow id parsed from the <c>Location</c> header. Throws
        /// <see cref="IcimsAlreadyAppliedException"/> when iCIMS reports an existing
        /// application for the candidate/job pair.
        /// </summary>
        Task<long> CreateWorkflowAsync(IcimsWorkflowPayload payload, CancellationToken ct);
    }

    /// <summary>
    /// Thrown when iCIMS rejects a <c>POST /people</c> because the email collides with
    /// an existing person profile. The adapter catches this and runs the by-email
    /// lookup failover before continuing.
    /// </summary>
    public sealed class IcimsDuplicateEmailException : Exception
    {
        public IcimsDuplicateEmailException(string email, string message, Exception? inner = null)
            : base(message, inner)
        {
            Email = email;
        }

        public string Email { get; }
    }

    /// <summary>
    /// Thrown when iCIMS rejects a <c>POST /applicantworkflows</c> because the
    /// candidate has already applied to the same requisition.
    /// </summary>
    public sealed class IcimsAlreadyAppliedException : Exception
    {
        public IcimsAlreadyAppliedException(string message, Exception? inner = null)
            : base(message, inner)
        {
        }
    }

    /// <summary>
    /// Generic upstream failure from the iCIMS Easy Apply service. Carries the HTTP
    /// status code returned (or 0 when the call failed without a response).
    /// </summary>
    public sealed class IcimsApplicationServiceException : Exception
    {
        public IcimsApplicationServiceException(int upstreamStatus, string message, Exception? inner = null)
            : base(message, inner)
        {
            UpstreamStatus = upstreamStatus;
        }

        public int UpstreamStatus { get; }
    }
}
