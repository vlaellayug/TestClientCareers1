using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace Ph.Alumni.Data.Migrations;

public sealed class AlumniMigrationComponent
    : INotificationHandler<UmbracoApplicationStartingNotification>
{
    private readonly ICoreScopeProvider scopeProvider;
    private readonly IMigrationPlanExecutor planExecutor;
    private readonly IKeyValueService keyValueService;
    private readonly IRuntimeState runtimeState;

    public AlumniMigrationComponent(
        ICoreScopeProvider scopeProvider,
        IMigrationPlanExecutor planExecutor,
        IKeyValueService keyValueService,
        IRuntimeState runtimeState)
    {
        this.scopeProvider = scopeProvider;
        this.planExecutor = planExecutor;
        this.keyValueService = keyValueService;
        this.runtimeState = runtimeState;
    }

    public void Handle(UmbracoApplicationStartingNotification notification)
    {
        if (runtimeState.Level < RuntimeLevel.Run)
        {
            return;
        }
        var upgrader = new Upgrader(new AlumniMigrationPlan());
        upgrader.Execute(planExecutor, scopeProvider, keyValueService);
    }
}
