using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Services.Migrations.EditorNotes
{
    /// <summary>
    /// Used to Migrate Too Orangey Editor Notes to Contentment Notes
    /// </summary>
    public sealed class EditorNotesMigrationService
    {
        private readonly ILogger<EditorNotesMigrationService> logger;
        private readonly IDataTypeService dataTypeService;
        private readonly PropertyEditorCollection propertyEditors;

        public EditorNotesMigrationService(ILogger<EditorNotesMigrationService> logger, IDataTypeService dataTypeService, PropertyEditorCollection propertyEditors)
        {
            this.logger = logger;
            this.dataTypeService = dataTypeService;
            this.propertyEditors = propertyEditors;
        }

        /// <summary>
        /// Runs the migration from editor notes to contentment notes
        /// </summary>
        /// <remarks>
        /// You may need to restart the site to complete this and see changes (to bust cache)
        /// </remarks>
        public void MigrateEditorNotesToContentment()
        {
            const string EditorNotesAlias = "tooorangey.EditorNotes";

            const string ContentmentNotesAlias = "Umbraco.Community.Contentment.Notes";

            logger.LogInformation("Running migration to migrate property editors of type {alias} to {newAlias}", EditorNotesAlias, ContentmentNotesAlias);

            var editorNotes = dataTypeService.GetByEditorAlias(EditorNotesAlias).ToList();

            if (editorNotes.Count == 0)
            {
                logger.LogInformation("There were no dataypes matching {alias} to migrate so quitting", EditorNotesAlias);
                return;
            }

            var contentmentEditor = propertyEditors.FirstOrDefault(x => x.Alias == ContentmentNotesAlias);

            if (contentmentEditor == null)
            {
                logger.LogInformation("Could not find a property editor matching the alias {alias} so aborting migration", ContentmentNotesAlias);
            }

            logger.LogInformation("About to migrate {count} property editors....", editorNotes.Count);

            int successCount = 0;

            foreach (var editorNote in editorNotes)
            {
                try
                {
                    Dictionary<string, object> config = editorNote.Configuration as Dictionary<string, object> ?? new();

                    config.Add("notes", config.GetValue("editorNotes") ?? string.Empty);
                    config.Remove("editorNotes");
                    config.Remove("noteRenderMode");
                    config.Add("hidePropertyGroup", 0);

                    editorNote.Editor = contentmentEditor;
                    editorNote.DatabaseType = global::Umbraco.Cms.Core.Models.ValueStorageType.Integer;

                    dataTypeService.Save(editorNote);
                    successCount++;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error migrating property editor {editor} {name}", editorNote.Id, editorNote.Name);
                }
            }

            if (successCount == editorNotes.Count)
            {
                logger.LogInformation("Successfully migrated {count} property editors from {alias} to {newAlias}. You may need to restart site to see changes.", successCount, EditorNotesAlias, ContentmentNotesAlias);
            }
            else if (successCount == 0)
            {
                logger.LogError("Critical failure! Failed to migrate any property editors from {alias} to {newAlias}. Check logs for errors.", EditorNotesAlias, ContentmentNotesAlias);
            }
            else
            {
                logger.LogWarning("Migrated {count} of {total} property editors from {alias} to {newAlias} with some failures. Check logs. You may need to restart site to see changes.", successCount, editorNotes.Count, EditorNotesAlias, ContentmentNotesAlias);
            }
        }
    }
}
