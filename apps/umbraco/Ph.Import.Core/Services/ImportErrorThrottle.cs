using Ph.BasePackage.Core;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Default <see cref="IImportErrorThrottle{T, N}"/> implementation. Register as a singleton to share state across
    /// transient <see cref="ImportServiceBase{T, N}"/> instances of the same closed generic type.
    /// </summary>
    public sealed class ImportErrorThrottle<T, N> : IImportErrorThrottle<T, N>
        where T : class
        where N : class, INewContent
    {
        private readonly object sync = new();
        private System.DateTime? lastSent;

        public bool ShouldSend(System.DateTime now, System.TimeSpan window)
        {
            lock (sync)
            {
                return !(lastSent.HasValue && lastSent.Value > now.Subtract(window) && lastSent.Value <= now);
            }
        }

        public void MarkSent(System.DateTime when)
        {
            lock (sync)
            {
                lastSent = when;
            }
        }
    }
}
