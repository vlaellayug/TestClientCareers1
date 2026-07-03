using Microsoft.AspNetCore.Http;
using System.Diagnostics.CodeAnalysis;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used to access session.
    /// </summary>
    public sealed class SessionManager : ISessionManager
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SessionManager(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// Gets the current session dynamically.
        /// </summary>
        public ISession? Session => _httpContextAccessor.HttpContext?.Session;

        /// <summary>
        /// Checks if session is available dynamically.
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Session))]
        public bool HasSession => Session != null;
    }
}