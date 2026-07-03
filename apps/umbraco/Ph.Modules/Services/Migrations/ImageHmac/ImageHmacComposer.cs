using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace Ph.Modules.Services.Migrations.ImageHmac
{
    // Registers the component that triggers the HMAC migration check on startup
    public sealed class ImageHmacComposer : ComponentComposer<ImageHmacMigrationComponent>
    {
    }

    // Registers the related worker service
    public sealed class RegisterImageHmacServices : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddTransient<ImageHmacGenerator>();
            builder.Services.AddTransient<BlockListHmacMigrator>();
        }
    }

    // COMPONENT (Triggers the plan)
    public sealed class ImageHmacMigrationComponent : IComponent
    {
        private readonly ICoreScopeProvider _scopeProvider;
        private readonly IMigrationPlanExecutor _migrationPlanExecutor;
        private readonly IKeyValueService _keyValueService;
        private readonly IRuntimeState _runtimeState;
        private readonly IOptions<ImagingSettings> _imagingSettings;
        private readonly ILogger<ImageHmacMigrationComponent> _logger;

        public ImageHmacMigrationComponent(ICoreScopeProvider scopeProvider, IMigrationPlanExecutor migrationPlanExecutor, IKeyValueService keyValueService, 
            IRuntimeState runtimeState, IOptions<ImagingSettings> imagingSettings, ILogger<ImageHmacMigrationComponent> logger)
        {
            _scopeProvider = scopeProvider;
            _migrationPlanExecutor = migrationPlanExecutor;
            _keyValueService = keyValueService;
            _runtimeState = runtimeState;
            _imagingSettings = imagingSettings;
            _logger = logger;
        }

        public void Initialize()
        {
            if (_runtimeState.Level < RuntimeLevel.Run) return;

            // CHECK: Is HMAC actually enabled in this environment?
            var hmacKey = _imagingSettings.Value.HMACSecretKey;

            if (hmacKey == null || hmacKey.Length == 0)
            {
                // If no key is configured, we must NOT run this migration.
                // It would corrupt image URLs by appending tokens that the server isn't configured to verify.
                _logger.LogDebug("BlockListImageHmacMigration: HMAC Secret Key is not configured. Skipping migration.");
                return;
            }

            // Define the Plan Name
            var migrationPlan = new MigrationPlan("BlockListImageHmacMigration");

            // Define the Step (From empty -> To State "AddHmacToRteImages")
            migrationPlan.From(string.Empty).To<ImageHmacMigration>("AddHmacToRteImages");

            var upgrader = new Upgrader(migrationPlan);

            // Execute
            upgrader.Execute(_migrationPlanExecutor, _scopeProvider, _keyValueService);
        }

        public void Terminate() { }
    }

    // MIGRATION (The actual unit of work)
    public sealed class ImageHmacMigration : MigrationBase
    {
        private readonly BlockListHmacMigrator _migrator;
        private readonly ILogger<ImageHmacMigration> _logger;

        public ImageHmacMigration(IMigrationContext context, BlockListHmacMigrator migrator, ILogger<ImageHmacMigration> logger)
            : base(context)
        {
            _migrator = migrator;
            _logger = logger;
        }

        protected override void Migrate()
        {
            _logger.LogInformation("HMAC Migration: Migration step started.");

            // Execute the batch logic
            _migrator.MigrateAll();

            _logger.LogInformation("HMAC Migration: Migration step finished.");
        }
    }
}