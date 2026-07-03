using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace Ph.Modules.Services.Migrations.EditorNotes
{
    /// <summary>
    /// Used to register the migration
    /// </summary>
    public sealed class EditorNotesComposer : ComponentComposer<EditorNotesMigrationComponent>
    {
    }

    /// <summary>
    /// Registers the migration service with DI
    /// </summary>
    public sealed class RegisterEditorNotesMigrationServices : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddSingleton<EditorNotesMigrationService>();
        }
    }

    /// <summary>
    /// Used to execute running the migration
    /// </summary>
    public sealed class EditorNotesMigrationComponent : IComponent
    {
        private readonly ICoreScopeProvider scopeProvider;
        private readonly IMigrationPlanExecutor migrationPlanExecutor;
        private readonly IKeyValueService keyValueService;
        private readonly IRuntimeState runtimeState;

        public EditorNotesMigrationComponent(ICoreScopeProvider scopeProvider, IMigrationPlanExecutor migrationPlanExecutor, IKeyValueService keyValueService, IRuntimeState runtimeState)
        {
            this.scopeProvider = scopeProvider;
            this.migrationPlanExecutor = migrationPlanExecutor;
            this.keyValueService = keyValueService;
            this.runtimeState = runtimeState;
        }

        public void Initialize()
        {
            if (runtimeState.Level < RuntimeLevel.Run)
            {
                return;
            }

            var migrationPlan = new MigrationPlan("EditorNotesMigration");

            migrationPlan.From(string.Empty).To<EditorNotesToContentmentMigration>("ContentmentNotes");

            var upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(migrationPlanExecutor, scopeProvider, keyValueService);
        }

        public void Terminate() { }
    }

    /// <summary>
    /// Used to perform the migration
    /// </summary>
    public sealed class EditorNotesToContentmentMigration : MigrationBase
    {
        private readonly EditorNotesMigrationService migrationService;

        public EditorNotesToContentmentMigration(IMigrationContext context, EditorNotesMigrationService migrationService) : base(context)
        {
            this.migrationService = migrationService;
        }

        protected override void Migrate()
        {
            migrationService.MigrateEditorNotesToContentment();
        }
    }
}
