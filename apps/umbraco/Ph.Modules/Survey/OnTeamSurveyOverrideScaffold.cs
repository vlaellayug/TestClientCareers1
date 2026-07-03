using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Survey
{
    /// <summary>
    /// When an editor clicks "Create" on a new <c>teamSurveyOverride</c> node under a
    /// <c>surveyPage</c>, pre-populate the section blocks in the editor UI with the values
    /// from the parent survey so the editor starts with a copy they can tweak — rather than
    /// an empty form. Fires before the editor renders, so values appear on first load.
    /// </summary>
    public partial class OnTeamSurveyOverrideScaffold : INotificationHandler<SendingContentNotification>
    {
        private const string TeamSurveyOverrideAlias = "teamSurveyOverride";
        private const string SurveyPageAlias = "surveyPage";

        private static readonly string[] SectionAliases =
        {
            "section1", "section2", "section3", "section4", "section5", "section6",
        };

        // Umbraco UDIs are `umb://<entity-type>/<32-hex>`. The format is rigid enough that a
        // direct regex replace is safer and vastly simpler than walking a JToken tree.
        private static readonly Regex UdiRegex = UdiRregexEvaluator();

        private readonly IContentService contentService;
        private readonly IDataTypeService dataTypeService;
        private readonly PropertyEditorCollection propertyEditors;
        private readonly ILogger<OnTeamSurveyOverrideScaffold> logger;

        public OnTeamSurveyOverrideScaffold(
            IContentService contentService,
            IDataTypeService dataTypeService,
            PropertyEditorCollection propertyEditors,
            ILogger<OnTeamSurveyOverrideScaffold> logger)
        {
            this.contentService = contentService;
            this.dataTypeService = dataTypeService;
            this.propertyEditors = propertyEditors;
            this.logger = logger;
        }

        public void Handle(SendingContentNotification notification)
        {
            if (!notification.Content.ContentTypeAlias.InvariantEquals(TeamSurveyOverrideAlias))
            {
                return;
            }

            // Only prefill brand-new, unsaved scaffolds — never existing nodes.
            if (notification.Content.Id != 0)
            {
                return;
            }

            if (notification.Content.ParentId is not int parentId)
            {
                return;
            }

            var parent = contentService.GetById(parentId);
            if (parent is null || !parent.ContentType.Alias.InvariantEquals(SurveyPageAlias))
            {
                return;
            }

            try
            {
                PrefillSectionsFromParent(notification.Content, parent);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed pre-filling survey sections for new team override scaffold (parent {parentId})", parent.Id);
            }
        }

        private void PrefillSectionsFromParent(ContentItemDisplay display, IContent parent)
        {
            foreach (var variant in display.Variants)
            {
                var culture = variant.Language?.IsoCode;

                foreach (var tab in variant.Tabs)
                {
                    if (tab.Properties is null)
                    {
                        continue;
                    }

                    foreach (var property in tab.Properties)
                    {
                        if (!SectionAliases.Contains(property.Alias))
                        {
                            continue;
                        }

                        var editorValue = ConvertToEditorValue(parent, property.Alias, culture);
                        if (editorValue != null)
                        {
                            property.Value = editorValue;
                        }
                    }
                }
            }
        }

        private object? ConvertToEditorValue(IContent parent, string propertyAlias, string? culture)
        {
            var parentProperty = parent.Properties[propertyAlias];
            if (parentProperty is null)
            {
                return null;
            }

            // Non-variant properties throw if a culture is passed to GetValue, so branch.
            var lookupCulture = parentProperty.PropertyType.VariesByCulture() ? culture : null;

            if (parentProperty.GetValue(lookupCulture) is not string raw || string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var dataType = dataTypeService.GetDataType(parentProperty.PropertyType.DataTypeId);
            if (dataType?.EditorAlias is null ||
                !propertyEditors.TryGet(dataType.EditorAlias, out var editor) ||
                editor is null)
            {
                return null;
            }

            // Regen UDIs on the stored JSON BEFORE running it through ToEditor, so reference
            // resolution (media pickers, etc.) works on the already-renumbered payload.
            var clone = (IProperty)parentProperty.DeepClone();
            clone.SetValue(RegenerateBlockUdis(raw), lookupCulture);

            return editor.GetValueEditor(dataType.Configuration).ToEditor(clone, lookupCulture);
        }

        // Replace every `umb://<type>/<32-hex>` with a freshly-generated UDI of the same type.
        // The map keeps the rewrite consistent within a single payload: when the same old UDI
        // appears again (e.g. layout.contentUdi pointing at contentData[].udi), it resolves to
        // the same new UDI so internal references stay intact.
        private static string RegenerateBlockUdis(string json)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            return UdiRegex.Replace(json, match =>
            {
                if (map.TryGetValue(match.Value, out var existing))
                {
                    return existing;
                }

                var prefix = match.Value[..(match.Value.LastIndexOf('/') + 1)];
                var fresh = prefix + Guid.NewGuid().ToString("N");
                map[match.Value] = fresh;
                return fresh;
            });
        }

        [GeneratedRegex(@"umb://[a-zA-Z]+/[0-9a-fA-F]{32}")]
        private static partial Regex UdiRregexEvaluator();
    }
}
