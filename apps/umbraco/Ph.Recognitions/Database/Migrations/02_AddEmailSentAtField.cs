using Microsoft.Extensions.Logging;
using Umbraco.Cms.Infrastructure.Migrations;

namespace Ph.Recognitions.Database.Migrations
{
    public class _02_AddEmailSentAtField : MigrationBase
    {
        public _02_AddEmailSentAtField(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running migration {MigrationStep}", nameof(_02_AddEmailSentAtField));

            // Deletes EmailSent column
            const string emailSentFieldName = "EmailSent";
            if (!ColumnExists(RecognitionsConfig.RecognitionsTableName, emailSentFieldName))
            {
                Logger.LogDebug("Field {FieldName} already deleted, skipping", emailSentFieldName);                
            }
            else 
            {
                Delete.Column(emailSentFieldName).FromTable(RecognitionsConfig.RecognitionsTableName).Do();
            }


            // Adds EmailSentDateUtc column
            const string emailSentDateUtcFieldName = "EmailSentDateUtc";
            if (ColumnExists(RecognitionsConfig.RecognitionsTableName, emailSentDateUtcFieldName))
            {
                Logger.LogDebug("Field {FieldName} already exists, skipping", emailSentDateUtcFieldName);
            }
            else
            {
                Create.Column(emailSentDateUtcFieldName)
                        .OnTable(RecognitionsConfig.RecognitionsTableName)
                        .AsDateTime()
                        .Nullable()
                        .Do();
            }

        }
    }
}
