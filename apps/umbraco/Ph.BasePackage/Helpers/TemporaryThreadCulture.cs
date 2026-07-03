using System.Globalization;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Used to temporarily set a thread culture within a using statement
    /// </summary>
    public class TemporaryThreadCulture : IDisposable
    {
        private readonly CultureInfo oldCulture;

        /// <summary>
        /// Create a new temporary thread culture inside a using statement that reverts back to the old one when closed
        /// </summary>
        /// <param name="newCulture">The culture you want to set</param>
        /// <example>
        /// <code>
        ///using (new TemporaryThreadCulture(new System.Globalization.CultureInfo("es")))
        ///{
        ///     @Umbraco.Dictionary("Search")
        ///}
        /// </code>
        /// </example>
        public TemporaryThreadCulture(CultureInfo newCulture) : this(newCulture, Thread.CurrentThread.CurrentCulture)
        {
        }

        /// <summary>
        /// Create a new temporary thread culture inside a using statement
        /// </summary>
        /// <param name="newCulture">The culture you want to set</param>
        /// <param name="oldCulture">The culture you want to revert back to afterward</param>
        public TemporaryThreadCulture(CultureInfo newCulture, CultureInfo oldCulture)
        {
            Thread.CurrentThread.CurrentCulture = newCulture;
            Thread.CurrentThread.CurrentUICulture = newCulture;
            this.oldCulture = oldCulture;
        }

        public void Dispose()
        {
            Thread.CurrentThread.CurrentCulture = oldCulture;
            Thread.CurrentThread.CurrentUICulture = oldCulture;
            GC.SuppressFinalize(this);
        }
    }
}
