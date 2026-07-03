using Ph.BasePackage.Core;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Tracks the last time an import error email was sent so repeated failures don't spam notifications.
    /// </summary>
    /// <remarks>
    /// Registered as a singleton per closed generic so each import service type has its own throttle window,
    /// matching the original per-generic static-field behaviour.
    /// </remarks>
    public interface IImportErrorThrottle<T, N>
        where T : class
        where N : class, INewContent
    {
        /// <summary>
        /// Returns true when the caller should send a notification (no prior send within the given window).
        /// </summary>
        bool ShouldSend(System.DateTime now, System.TimeSpan window);

        /// <summary>
        /// Records that a notification has been sent.
        /// </summary>
        void MarkSent(System.DateTime when);
    }
}
