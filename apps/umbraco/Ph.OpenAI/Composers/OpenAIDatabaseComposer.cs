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

namespace Ph.OpenAI.Composers
{
    public sealed class OpenAIDatabaseComposer : ComponentComposer<OpenAIDataComponent>
    {
    }

    public sealed class OpenAIDataComponent : IComponent
    {
        private readonly ICoreScopeProvider _coreScopeProvider;
        private readonly IMigrationPlanExecutor _migrationPlanExecutor;
        private readonly IKeyValueService _keyValueService;
        private readonly IRuntimeState _runtimeState;

        public OpenAIDataComponent(ICoreScopeProvider coreScopeProvider, IMigrationPlanExecutor migrationPlanExecutor, IKeyValueService keyValueService, IRuntimeState runtimeState)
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

            // Open AI Token Log

            var migrationPlan = new MigrationPlan(OpenAIConfig.TokenLogTableName);

            migrationPlan.From(string.Empty).To<AddOpenAITokenLogTable>("openailog-db");

            var upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);
        }

        public void Terminate()
        {
        }
    }

    /// <summary>
    /// Creates Open AI token log and runs any migrations
    /// </summary>
    internal sealed class AddOpenAITokenLogTable : MigrationBase
    {
        public AddOpenAITokenLogTable(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddOpenAITokenLogTable));

            // Check if table exists; if not, create it
            if (!TableExists(OpenAIConfig.TokenLogTableName))
            {
                Create.Table<InitialTokenLogSchema>().Do();
                Logger.LogDebug("Created new database table {DbTable} from {schema}.", OpenAIConfig.TokenLogTableName, nameof(InitialTokenLogSchema));
            }
        }

        /// <summary>
        /// This is used to create the initial Open AI Token Log - not to be used as a DTO
        /// </summary>
        [TableName(OpenAIConfig.TokenLogTableName)]
        [PrimaryKey("Id", AutoIncrement = false)]
        [ExplicitColumns]
        internal sealed class InitialTokenLogSchema
        {
            /// <summary>
            /// The unique identifier for this run
            /// </summary>
            [PrimaryKeyColumn(AutoIncrement = true)]
            [Column("Id")]
            public int Id { get; set; }

            /// <summary>
            /// The request ID returned by OpenAI
            /// </summary>
            [Column("RequestId")]
            public string RequestId { get; set; } = string.Empty;

            /// <summary>
            /// The model used for the request
            /// </summary>
            [Column("Model")]
            public string Model { get; set; } = string.Empty;

            /// <summary>
            /// The date/time the request was made
            /// </summary>
            [Column("RequestDate")]
            public DateTime RequestDate { get; set; }

            /// <summary>
            /// The Umbraco user ID making the request
            /// </summary>
            [Column("UserId")]
            public int UserId { get; set; } = -1;

            /// <summary>
            /// The number of tokens in prompt
            /// </summary>
            [Column("PromptTokens")]
            public int PromptTokens { get; set; }

            /// <summary>
            /// The number of tokens in response
            /// </summary>
            [Column("CompletionTokens")]
            public int CompletionTokens { get; set; }

            /// <summary>
            /// The total number of tokens used
            /// </summary>
            [Column("TotalTokens")]
            public int TotalTokens { get; set; }
        }
    }
}
