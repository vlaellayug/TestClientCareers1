using Microsoft.Extensions.Logging;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.JobAlerts.Composers
{
    /// <summary>
    /// Used to programatically create tables to contain job alert subscriptions and job alert run stats
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/13.latest/extending/database
    /// </remarks>
    public sealed class JobAlertsDatabaseComposer : ComponentComposer<JobAlertDataComponent>
    {
    }

    /// <summary>
    /// Component to create the job alert tables and perform any migrations
    /// </summary>
    public class JobAlertDataComponent : IComponent
    {
        private readonly ICoreScopeProvider _coreScopeProvider;
        private readonly IMigrationPlanExecutor _migrationPlanExecutor;
        private readonly IKeyValueService _keyValueService;
        private readonly IRuntimeState _runtimeState;

        public JobAlertDataComponent(ICoreScopeProvider coreScopeProvider, IMigrationPlanExecutor migrationPlanExecutor, IKeyValueService keyValueService, IRuntimeState runtimeState)
        {
            _coreScopeProvider = coreScopeProvider;
            _migrationPlanExecutor = migrationPlanExecutor;
            _keyValueService = keyValueService;
            _runtimeState = runtimeState;
        }

        public void Initialize()
        {
            if (_runtimeState.Level < RuntimeLevel.Run)
            {
                return;
            }

            // Job Alert Emails data

            var migrationPlan = new MigrationPlan(JobAlertConfig.JobAlertTableName);

            migrationPlan.From(string.Empty).To<AddJobAlertDataTable>("jobalert-db");

            var upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);

            // Job Alert Runs

            migrationPlan = new MigrationPlan(JobAlertConfig.JobAlertRunTableName);

            migrationPlan.From(string.Empty).To<AddJobAlertRunStatsTable>("jobalertstats-db");

            upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);

            // Pending sends durable queue

            migrationPlan = new MigrationPlan(JobAlertConfig.JobAlertPendingSendTableName);

            migrationPlan.From(string.Empty).To<AddJobAlertPendingSendTable>("jobalertpendingsend-db");
            migrationPlan.To<RepairJobAlertPendingSendSubscriptionBucketIndex>("jobalertpendingsend-subscription-bucket-index-db");

            upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);
        }

        public void Terminate()
        {
        }
    }

    /// <summary>
    /// Creates Job Alert email table and runs any migrations
    /// </summary>
    public sealed class AddJobAlertDataTable : MigrationBase
    {
        public AddJobAlertDataTable(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddJobAlertDataTable));

            // Check if table exists; if not, create it
            if (!TableExists(JobAlertConfig.JobAlertTableName))
            {
                Create.Table<InitialJobAlertDataSchema>().Do();
                Logger.LogDebug("Created new database table {DbTable} from {schema}.", JobAlertConfig.JobAlertTableName, nameof(InitialJobAlertDataSchema));
            }
        }

        /// <summary>
        /// This is used to create the initial job alert subscribition schema - not to be used as a DTO
        /// </summary>
        [TableName(JobAlertConfig.JobAlertTableName)]
        [PrimaryKey("Id", AutoIncrement = false)]
        [ExplicitColumns]
        internal sealed class InitialJobAlertDataSchema
        {
            [PrimaryKeyColumn(AutoIncrement = false)]
            [Column("Id")]
            public Guid Id { get; set; }

            [Column("Email")]
            [Length(256)]
            public string Email { get; set; } = string.Empty;

            [Column("Culture")]
            [Length(14)]
            public string Culture { get; set; } = string.Empty;

            [Column("CreateDate")]
            public DateTime CreateDate { get; set; }

            [Column("Query")]
            [Length(2048)]
            public string Query { get; set; } = string.Empty;

            [Column("Active")]
            public bool Active { get; set; }

            [Column("LastSendDate")]
            [NullSetting(NullSetting = NullSettings.Null)]
            public DateTime? LastSendDate { get; set; }

            [Column("EmailsSent")]
            public int EmailsSent { get; set; }

            [Column("FailedCount")]
            public int FailedCount { get; set; }
        }
    }

    /// <summary>
    /// Creates job alert run stats table and performs any migrations
    /// </summary>
    public sealed class AddJobAlertRunStatsTable : MigrationBase
    {
        public AddJobAlertRunStatsTable(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddJobAlertRunStatsTable));

            // Check if table exists; if not, create it
            if (!TableExists(JobAlertConfig.JobAlertRunTableName))
            {
                Create.Table<InitialJobAlertRunStatsSchema>().Do();
                Logger.LogDebug("Created new database table {DbTable} from {Schema}.", JobAlertConfig.JobAlertRunTableName, nameof(InitialJobAlertRunStatsSchema));
            }
        }

        /// <summary>
        /// This is used to create the initial job alert run stats schema - not to be used as a DTO
        /// </summary>
        [TableName(JobAlertConfig.JobAlertRunTableName)]
        [PrimaryKey("Id", AutoIncrement = true)]
        [ExplicitColumns]
        internal sealed class InitialJobAlertRunStatsSchema
        {
            /// <summary>
            /// The unique identifier for this run
            /// </summary>
            [PrimaryKeyColumn(AutoIncrement = true)]
            [Column("Id")]
            public int Id { get; set; }

            /// <summary>
            /// The date/time this run starts
            /// </summary>
            [Column("StartDate")]
            public DateTime StartDate { get; set; }

            /// <summary>
            /// The date/time that emails start to be sent
            /// </summary>
            [Column("SendDate")]
            [NullSetting(NullSetting = NullSettings.Null)]
            public DateTime? SendDate { get; set; }

            /// <summary>
            /// The date this run ended
            /// </summary>
            [Column("FinishDate")]
            [NullSetting(NullSetting = NullSettings.Null)]
            public DateTime? FinishDate { get; set; }

            /// <summary>
            /// The running total of all emails sent in this run
            /// </summary>
            [Column("EmailsSent")]
            public int EmailsSent { get; set; }

            /// <summary>
            /// A rolling count of how many times emails failed to be sent in this run
            /// </summary>
            [Column("FailedCount")]
            public int FailedCount { get; set; }

            /// <summary>
            /// How many inactive accounts were deleted by the maintenance service
            /// </summary>
            [Column("Deleted")]
            public int DeletedCount { get; set; }

            /// <summary>
            /// Whether it completed succesfully
            /// </summary>
            [Column("Completed")]
            public bool Completed { get; set; }

            /// <summary>
            /// Optional information message
            /// </summary>
            [Column("Message")]
            [NullSetting(NullSetting = NullSettings.Null)]
            [Length(512)]
            public string? Message { get; set; }
        }
    }

    /// <summary>
    /// Creates the durable queue table that backs the alert send pipeline.
    /// </summary>
    public sealed class AddJobAlertPendingSendTable : MigrationBase
    {
        public AddJobAlertPendingSendTable(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddJobAlertPendingSendTable));

            if (!TableExists(JobAlertConfig.JobAlertPendingSendTableName))
            {
                Create.Table<InitialJobAlertPendingSendSchema>().Do();
                Logger.LogDebug("Created new database table {DbTable} from {Schema}.", JobAlertConfig.JobAlertPendingSendTableName, nameof(InitialJobAlertPendingSendSchema));

                // Idempotency: a given subscription can only have one pending send per logical bucket date.
                // SQL Server creates this as nonclustered because the primary key on Id is already clustered.
                Create.Index("IX_JobAlertPendingSend_Subscription_Bucket")
                    .OnTable(JobAlertConfig.JobAlertPendingSendTableName)
                    .OnColumn("SubscriptionId").Ascending()
                    .OnColumn("BucketDate").Ascending()
                    .WithOptions().Unique()
                    .Do();

                // Drain query: WHERE Status=Pending AND NextAttemptAt <= UTCNOW ORDER BY NextAttemptAt
                Create.Index("IX_JobAlertPendingSend_Status_NextAttempt")
                    .OnTable(JobAlertConfig.JobAlertPendingSendTableName)
                    .OnColumn("Status").Ascending()
                    .OnColumn("NextAttemptAt").Ascending()
                    .WithOptions().NonClustered()
                    .Do();
            }
        }

        /// <summary>
        /// Initial schema for the pending send queue. Used only to create the table — not a runtime DTO.
        /// </summary>
        [TableName(JobAlertConfig.JobAlertPendingSendTableName)]
        [PrimaryKey("Id", AutoIncrement = true)]
        [ExplicitColumns]
        internal sealed class InitialJobAlertPendingSendSchema
        {
            [PrimaryKeyColumn(AutoIncrement = true)]
            [Column("Id")]
            public long Id { get; set; }

            [Column("SubscriptionId")]
            public Guid SubscriptionId { get; set; }

            [Column("BucketDate")]
            public DateTime BucketDate { get; set; }

            [Column("Status")]
            public byte Status { get; set; }

            [Column("AttemptCount")]
            public int AttemptCount { get; set; }

            [Column("NextAttemptAt")]
            public DateTime NextAttemptAt { get; set; }

            [Column("LastError")]
            [NullSetting(NullSetting = NullSettings.Null)]
            [Length(512)]
            public string? LastError { get; set; }

            [Column("PayloadJson")]
            [NullSetting(NullSetting = NullSettings.Null)]
            [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
            public string? PayloadJson { get; set; }

            [Column("CorrelationId")]
            public Guid CorrelationId { get; set; }

            [Column("CreatedAt")]
            public DateTime CreatedAt { get; set; }

            [Column("UpdatedAt")]
            public DateTime UpdatedAt { get; set; }
        }
    }

    /// <summary>
    /// Repairs the pending-send idempotency index for databases created with the earlier non-unique fluent chain.
    /// </summary>
    public sealed class RepairJobAlertPendingSendSubscriptionBucketIndex : MigrationBase
    {
        private const string IndexName = "IX_JobAlertPendingSend_Subscription_Bucket";

        public RepairJobAlertPendingSendSubscriptionBucketIndex(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(RepairJobAlertPendingSendSubscriptionBucketIndex));

            if (!TableExists(JobAlertConfig.JobAlertPendingSendTableName))
            {
                return;
            }

            if (IndexExists(IndexName))
            {
                Delete.Index(IndexName)
                    .OnTable(JobAlertConfig.JobAlertPendingSendTableName)
                    .Do();
            }

            Create.Index(IndexName)
                .OnTable(JobAlertConfig.JobAlertPendingSendTableName)
                .OnColumn("SubscriptionId").Ascending()
                .OnColumn("BucketDate").Ascending()
                .WithOptions().Unique()
                .Do();
        }
    }
}
