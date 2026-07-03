using Microsoft.Extensions.Logging;
using NPoco;
using Ph.Import.Core.Models;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.Import.Core
{
    /// <summary>
    /// Composer used to create the <see cref="ImportConfig.ImportLogTableName"/> table as a migration at start-up
    /// </summary>
    public class DatabaseTableComposer : ComponentComposer<LogTableComponent>
    {
    }

    public sealed class LogTableComponent : IComponent
    {
        private readonly ICoreScopeProvider coreScopeProvider;
        private readonly IMigrationPlanExecutor migrationPlanExecutor;
        private readonly IKeyValueService keyValueService;
        private readonly IRuntimeState runtimeState;

        public LogTableComponent(ICoreScopeProvider coreScopeProvider, IMigrationPlanExecutor migrationPlanExecutor, IKeyValueService keyValueService, IRuntimeState runtimeState)
        {
            this.coreScopeProvider = coreScopeProvider;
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

            // Import Log Table

            var migrationPlan = new MigrationPlan(ImportConfig.ImportLogTableName);

            migrationPlan
                .From(string.Empty)
                .To<AddImportLogTable>(ImportConfig.ImportLogTableName)
                .To<AddWasFullRefreshColumn>(ImportConfig.ImportLogTableName + ":WasFullRefresh");

            var upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(migrationPlanExecutor, coreScopeProvider, keyValueService);
        }

        public void Terminate()
        {
        }

        /// <summary>
        /// Creates the table and runs any migrations
        /// </summary>
        private sealed class AddImportLogTable : MigrationBase
        {
            public AddImportLogTable(IMigrationContext context) : base(context)
            {
            }

            protected override void Migrate()
            {
                Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddImportLogTable));

                // Check if table exists; if not, create it
                if (!TableExists(ImportConfig.ImportLogTableName))
                {
                    Create.Table<InitialImportLogSchema>().Do();
                    Logger.LogDebug("Created new database table {DbTable} from {schema}.", ImportConfig.ImportLogTableName, nameof(InitialImportLogSchema));
                }
            }

            /// <summary>
            /// This is used to create the initial <see cref="ImportConfig.ImportLogTableName"/>
            /// </summary>
            [TableName(ImportConfig.ImportLogTableName)]
            [PrimaryKey("Id", AutoIncrement = false)]
            [ExplicitColumns]
            internal sealed class InitialImportLogSchema : ImportLogEntryBase
            {
                [Column("MessagesJson")]
                [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
                [NullSetting(NullSetting = NullSettings.Null)]
                public string? MessagesJson { get; set; }
            }
        }

        /// <summary>
        /// Adds the <c>WasFullRefresh</c> column to <see cref="ImportConfig.ImportLogTableName"/> for environments that already
        /// have the table at the pre-summary-skip schema. New installs get the column via <see cref="ImportLogEntryBase"/>;
        /// Umbraco's <c>Create.Table</c> only runs on a missing table, so this step patches existing tables.
        /// </summary>
        private sealed class AddWasFullRefreshColumn : MigrationBase
        {
            public AddWasFullRefreshColumn(IMigrationContext context) : base(context)
            {
            }

            protected override void Migrate()
            {
                Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddWasFullRefreshColumn));

                if (!TableExists(ImportConfig.ImportLogTableName))
                {
                    // Fresh install — InitialImportLogSchema already includes the column via ImportLogEntryBase.
                    return;
                }

                if (ColumnExists(ImportConfig.ImportLogTableName, "WasFullRefresh"))
                {
                    return;
                }

                Alter.Table(ImportConfig.ImportLogTableName)
                    .AddColumn("WasFullRefresh")
                    .AsBoolean()
                    .NotNullable()
                    .WithDefaultValue(false)
                    .Do();

                Logger.LogInformation("Added WasFullRefresh column to {DbTable}", ImportConfig.ImportLogTableName);
            }
        }
    }
}
