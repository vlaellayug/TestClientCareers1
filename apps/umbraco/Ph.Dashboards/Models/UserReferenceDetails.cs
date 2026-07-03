using Newtonsoft.Json;

namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Detailed breakdown of a user's database references
    /// </summary>
    public sealed class UserReferenceDetails
    {
        [JsonProperty("userId")]
        public int UserId { get; set; }

        [JsonProperty("userName")]
        public string UserName { get; set; } = string.Empty;

        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;

        [JsonProperty("references")]
        public List<UserReferenceTable> References { get; set; } = [];

        [JsonProperty("criticalReferenceCount")]
        public int CriticalReferenceCount => References.Where(r => r.IsCritical).Sum(r => r.Count);

        [JsonProperty("canDelete")]
        public bool CanDelete => CriticalReferenceCount == 0;
    }

    /// <summary>
    /// Reference count for a specific table
    /// </summary>
    public sealed class UserReferenceTable
    {
        [JsonProperty("tableName")]
        public string TableName { get; set; } = string.Empty;

        [JsonProperty("columnName")]
        public string ColumnName { get; set; } = string.Empty;

        [JsonProperty("count")]
        public int Count { get; set; }

        [JsonProperty("isCritical")]
        public bool IsCritical { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>
    /// Data from a specific reference table
    /// </summary>
    public sealed class UserReferenceData
    {
        [JsonProperty("tableName")]
        public string TableName { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;

        [JsonProperty("columns")]
        public List<string> Columns { get; set; } = [];

        [JsonProperty("rows")]
        public List<Dictionary<string, object?>> Rows { get; set; } = [];

        [JsonProperty("totalCount")]
        public int TotalCount { get; set; }
    }
}
