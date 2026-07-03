using System.Reflection;
using Ph.BasePackage.Extensions;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Umbraco.Cms.Core.Composing;

namespace Ph.Import.Ats
{
    /// <summary>
    /// This is the main Index composer that selects the ones we want to "wire up" i.e. AzureSearch or GTS.
    /// It now also honors an optional AtsProviderAttribute on the same type:
    /// - If present, it must match the configured ATS name.
    /// - If absent, the type is treated as ATS-agnostic and still included if IndexProvider matches.
    /// </summary>
    public sealed class IndexProviderComposer : ProviderComposerBase, IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // 1) grab config:
            var importConfig = builder.Config.GetPhSection(ImportConfig.ConfigSectionName);
            var providerString = importConfig[ImportConfig.IndexProviderKey];

            if (!Enum.TryParse<IndexProviderType>(providerString, true, out var indexProvider))
            {
                throw new InvalidOperationException(
                    $"Invalid or missing '{ImportConfig.IndexProviderKey}' value: '{providerString}'. " +
                    $"Please configure in Ph:Import:{ImportConfig.IndexProviderKey}. " +
                    $"Valid values: {string.Join(", ", Enum.GetNames(typeof(IndexProviderType)))}");
            }

            // Also read ATS provider so we can allow combo-specific registrations
            var atsProviderName = importConfig[ImportConfig.AtsProviderKey];
            if (string.IsNullOrWhiteSpace(atsProviderName))
            {
                throw new InvalidOperationException(
                    $"Invalid or missing '{ImportConfig.AtsProviderKey}'. " +
                    $"Please configure in Ph:Import:{ImportConfig.AtsProviderKey}.");
            }

            // 2) scan for all IIndexProviderComposer implementers:
            var provTypes = GetAssembliesOfType<IIndexProviderComposer>();

            // 3) pick types where IndexProvider matches, and if an AtsProviderAttribute exists, it must match too
            var matches = provTypes
                .Where(t =>
                {
                    var idx = t.GetCustomAttribute<IndexProviderAttribute>();
                    if (idx?.Provider != indexProvider) return false;

                    var ats = t.GetCustomAttribute<AtsProviderAttribute>();
                    // If no AtsProviderAttribute, treat as ATS-agnostic (back-compat)
                    return ats == null || ats.Name.Equals(atsProviderName, StringComparison.OrdinalIgnoreCase);
                })
                .ToArray();

            if (matches.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Fatal error! No IIndexProviderComposer found for provider '{indexProvider}' " +
                    $"(ATS: '{atsProviderName}').");
            }

            foreach (var match in matches)
            {
                var instance = (IIndexProviderComposer?)Activator.CreateInstance(match);
                instance?.Compose(builder);
            }
        }
    }
}
