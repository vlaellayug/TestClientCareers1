using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.OpenAI.Models
{
    /// <summary>
    /// Represents an entry in the Token Log database table
    /// </summary>
    [TableName(OpenAIConfig.TokenLogTableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public class TokenLogEntry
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
