using System.Reflection;

namespace Ph.Import.Core.Composing
{
    /// <summary>
    /// Base for the provider composer
    /// </summary>
    /// <remarks>
    /// Discovery relies on candidate provider assemblies being already loaded into the AppDomain at the time the
    /// composer runs. In practice this is guaranteed because <c>Ph.Import.Ats</c> has direct project references to
    /// every leaf provider assembly, forcing the runtime to load them eagerly. If you ever add a provider whose
    /// assembly is not statically referenced from the import wiring layer, it will not be discovered here.
    /// </remarks>
    public abstract class ProviderComposerBase()
    {
        // Enumerated once per app lifetime: cached concrete (non-interface, non-abstract) types from all loaded
        // Ph.* assemblies. Type-load failures from any one assembly are tolerated so a single bad assembly does
        // not abort startup with a confusing ReflectionTypeLoadException.
        private static readonly Lazy<Type[]> _phConcreteTypes = new(() =>
            AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name?.StartsWith("Ph.", StringComparison.OrdinalIgnoreCase) == true)
                .SelectMany(GetTypesSafe)
                .Where(t => t.IsClass && !t.IsAbstract)
                .ToArray());

        /// <summary>
        /// Gets the concrete types in loaded Ph.* assemblies that implement <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The type</typeparam>
        /// <returns>A list of types</returns>
        /// <exception cref="InvalidOperationException">If there are no matches</exception>
        public static IEnumerable<Type> GetAssembliesOfType<T>() where T : IProviderComposer
        {
            var types = _phConcreteTypes.Value.Where(typeof(T).IsAssignableFrom).ToArray();

            if (types.Length == 0)
            {
                throw new InvalidOperationException($"Fatal error - no assemblies registered that implement the {typeof(T)}. You need at least one that matches the configured provider.");
            }

            return types;
        }

        private static IEnumerable<Type> GetTypesSafe(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(t => t is not null)!;
            }
        }
    }
}
