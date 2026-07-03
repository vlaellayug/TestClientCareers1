using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace Ph.Modules.Services.Migrations.UserEmails
{
    /// <summary>
    /// Used to register the user migration
    /// </summary>
    public sealed class UserMigrationComposer : ComponentComposer<UserMigrationComponent>
    {
    }

    /// <summary>
    /// Registers the migration service with DI
    /// </summary>
    public sealed class RegisterUserMigrationServices : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddSingleton<UserMigrationService>();
        }
    }

    /// <summary>
    /// Used to execute running the migration
    /// </summary>
    public sealed class UserMigrationComponent : IComponent
    {
        private readonly ICoreScopeProvider scopeProvider;
        private readonly IMigrationPlanExecutor migrationPlanExecutor;
        private readonly IKeyValueService keyValueService;
        private readonly IRuntimeState runtimeState;

        public UserMigrationComponent(ICoreScopeProvider scopeProvider, IMigrationPlanExecutor migrationPlanExecutor, IKeyValueService keyValueService, IRuntimeState runtimeState)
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

            var migrationPlan = new MigrationPlan("PhCreativeUserMigration");

            migrationPlan.From(string.Empty).To<PhCreativeToHappyDanceUserMigration>("HappyDanceUsers");

            var upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(migrationPlanExecutor, scopeProvider, keyValueService);
        }

        public void Terminate() { }
    }

    /// <summary>
    /// Used to perform the migration from Ph to HappyDance users
    /// </summary>
    public sealed class PhCreativeToHappyDanceUserMigration : MigrationBase
    {
        private readonly UserMigrationService userMigrationService;

        public PhCreativeToHappyDanceUserMigration(IMigrationContext context, UserMigrationService userMigrationService) : base(context)
        {
            this.userMigrationService = userMigrationService;
        }

        protected override void Migrate()
        {
            userMigrationService.UpdateUsersToHappyDance();
        }
    }
}
