using System.Reflection;
using Ph.BasePackage.Extensions;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Umbraco.Cms.Core.Composing;

namespace Ph.Import.Ats
{
    /// <summary>
    /// This is the main ATS composer that selects the one we want to "wire up" using reflection at start-up. 
    /// ATS integrations are now composed with this rather than <see cref="IComposer"/>.
    /// Do NOT register services directly with <see cref="IComposer"/> any more, use this composer instead.
    /// </summary>
    public class AtsProviderComposer : ProviderComposerBase, IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var import = builder.Config.GetPhSection(ImportConfig.ConfigSectionName);
            var atsName = import[ImportConfig.AtsProviderKey];
            var indexString = import[ImportConfig.IndexProviderKey];

            if (!Enum.TryParse<IndexProviderType>(indexString, true, out var indexProvider))
                throw new InvalidOperationException($"Invalid Index provider '{indexString}'. Please ensure a valid one is set in Ph:Import:IndexProvider appSettings. Valid examples are {IndexProviderType.AzureSearch} or {IndexProviderType.GTS}.");

            if (string.IsNullOrWhiteSpace(atsName))
                throw new InvalidOperationException("Missing ATS provider. Please ensure one is set in Ph:Import:AtsProvider in appSettings.");

            var candidates = GetAssembliesOfType<IAtsProviderComposer>()
                .Where(t => t.IsClass && !t.IsAbstract)
                .Where(t =>
                {
                    // Must match ATS name
                    var ats = t.GetCustomAttribute<AtsProviderAttribute>();
                    if (ats == null || !ats.Name.Equals(atsName, StringComparison.OrdinalIgnoreCase)) return false;

                    // If an IndexProvider attribute exists, it must also match
                    var idx = t.GetCustomAttribute<IndexProviderAttribute>();
                    return idx == null || idx.Provider == indexProvider;
                })
                .ToArray();

            if (candidates.Length == 0)
                throw new InvalidOperationException($"No IAtsProviderComposer found for ATS '{atsName}' (Index: {indexProvider}).");

            foreach (var type in candidates)
                ((IAtsProviderComposer)Activator.CreateInstance(type)!).Compose(builder);
        }
    }
}
