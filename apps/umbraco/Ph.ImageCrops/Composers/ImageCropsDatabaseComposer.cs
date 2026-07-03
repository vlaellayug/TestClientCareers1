using Microsoft.Extensions.Logging;
using Ph.ImageCrops.Data;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace Ph.ImageCrops.Composers
{
    /// <summary>
    /// Composer to create the crop generation queue table
    /// </summary>
    public sealed class ImageCropsDatabaseComposer : ComponentComposer<ImageCropsDataComponent>
    {
    }

    /// <summary>
    /// Component to create the image crops table and perform any migrations
    /// </summary>
    public class ImageCropsDataComponent : IComponent
    {
        private readonly ICoreScopeProvider coreScopeProvider;
        private readonly IMigrationPlanExecutor migrationPlanExecutor;
        private readonly IKeyValueService keyValueService;
        private readonly IRuntimeState runtimeState;

        public ImageCropsDataComponent(
            ICoreScopeProvider coreScopeProvider,
            IMigrationPlanExecutor migrationPlanExecutor,
            IKeyValueService keyValueService,
            IRuntimeState runtimeState)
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

            var migrationPlan = new MigrationPlan("HdCropGenerationQueue");
            migrationPlan.From(string.Empty)
                .To<AddCropGenerationQueueTable>("hd-imagecrops-db-v1")
                .To<AddProcessingStartedUtcColumn>("hd-imagecrops-db-v2")
                .To<AddCropAliasesColumn>("hd-imagecrops-db-v3");

            var upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(migrationPlanExecutor, coreScopeProvider, keyValueService);
        }

        public void Terminate()
        {
        }
    }

    /// <summary>
    /// Migration to create the crop generation queue table
    /// </summary>
    public sealed class AddCropGenerationQueueTable : MigrationBase
    {

        public AddCropGenerationQueueTable(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddCropGenerationQueueTable));

            if (!TableExists(CropGenerationQueueItem.TableName))
            {
                Create.Table<CropGenerationQueueItem>().Do();
                Logger.LogDebug("Created new database table {DbTable}", CropGenerationQueueItem.TableName);
            }
        }
    }

    /// <summary>
    /// Migration to add ProcessingStartedUtc column
    /// </summary>
    public sealed class AddProcessingStartedUtcColumn : MigrationBase
    {
        public AddProcessingStartedUtcColumn(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddProcessingStartedUtcColumn));

            if (TableExists(CropGenerationQueueItem.TableName))
            {
                if (!ColumnExists(CropGenerationQueueItem.TableName, "ProcessingStartedUtc"))
                {
                    Alter.Table(CropGenerationQueueItem.TableName)
                        .AddColumn("ProcessingStartedUtc").AsDateTime().Nullable()
                        .Do();

                    Logger.LogDebug("Added ProcessingStartedUtc column to {DbTable}", CropGenerationQueueItem.TableName);
                }
            }
        }
    }

    /// <summary>
    /// Migration to add CropAliases column (scoped regeneration filter)
    /// </summary>
    public sealed class AddCropAliasesColumn : MigrationBase
    {
        public AddCropAliasesColumn(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddCropAliasesColumn));

            if (TableExists(CropGenerationQueueItem.TableName))
            {
                if (!ColumnExists(CropGenerationQueueItem.TableName, "CropAliases"))
                {
                    Alter.Table(CropGenerationQueueItem.TableName)
                        .AddColumn("CropAliases").AsString(500).Nullable()
                        .Do();

                    Logger.LogDebug("Added CropAliases column to {DbTable}", CropGenerationQueueItem.TableName);
                }
            }
        }
    }
}
