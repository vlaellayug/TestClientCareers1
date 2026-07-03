using System.Reflection;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helper for reflecting stuff
    /// </summary>
    public static class ReflectionHelper
    {
        /// <summary>
        /// Gets all types assignable from a base type loaded from those loaded in current app domain's assemblies (ie. /bin folder)
        /// </summary>
        /// <param name="baseType">The type you want to find what are assignable</param>
        /// <returns>A collection of assigned types</returns>
        public static IEnumerable<Type> GetTypesAssignableFrom(Type baseType)
        {
            return AppDomain.CurrentDomain.GetAssemblies().
                SelectMany(s => GetTypesThatCanBeLoaded(s)).
                Where(p => baseType.IsAssignableFrom(p) && p.IsClass && !p.IsAbstract);
        }

        /// <summary>
        /// Gets all the types that can be loaded for a given assembly
        /// </summary>
        /// <param name="assembly">The assembly to get types from</param>
        /// <returns>A collection of assignable types</returns>
        public static IEnumerable<Type> GetTypesThatCanBeLoaded(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                var types = e.Types.Where(t => t is not null);

#pragma warning disable CS8619 // Nullability of reference types in value doesn't match target type.
                return types;
#pragma warning restore CS8619 // Nullability of reference types in value doesn't match target type.
            }
        }
    }
}