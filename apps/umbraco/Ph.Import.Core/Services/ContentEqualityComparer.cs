using Ph.BasePackage.Core;
using System.Diagnostics.CodeAnalysis;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Used to compare two objects that implement the <see cref="INewContent"/> interface to determine whether they are the same
    /// </summary>
    /// <remarks>
    /// This is true if they are the same reference or they have the same Identifier value.
    /// </remarks>
    public sealed class ContentEqualityComparer : IEqualityComparer<INewContent>
    {
        public bool Equals(INewContent? x, INewContent? y)
        {
            if (ReferenceEquals(x, y)) return true;

            if (x is null || y is null) return false;

            return string.Equals(x.Identifier, y.Identifier, StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode([DisallowNull] INewContent obj)
        {
            // Treat null or empty Identifier as no content => hash code 0
            if (obj is null || string.IsNullOrEmpty(obj.Identifier))
            {
                return 0;
            }

            return obj.Identifier.GetHashCode(StringComparison.OrdinalIgnoreCase);
        }
    }
}
