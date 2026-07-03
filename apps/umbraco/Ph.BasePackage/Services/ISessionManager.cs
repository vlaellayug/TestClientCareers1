using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used to manage session state
    /// </summary>
    public interface ISessionManager
    {
        /// <summary>
        /// Checks whether session is set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Session))]
        bool HasSession { get; }

        /// <summary>
        /// Gets a reference to the session
        /// </summary>
        ISession? Session { get; }
    }
}