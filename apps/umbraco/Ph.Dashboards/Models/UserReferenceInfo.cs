using Newtonsoft.Json;

namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Summary information about a user and their database references
    /// </summary>
    public sealed class UserReferenceInfo
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("key")]
        public Guid Key { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;

        [JsonProperty("username")]
        public string Username { get; set; } = string.Empty;

        [JsonProperty("isDisabled")]
        public bool IsDisabled { get; set; }

        [JsonProperty("isLockedOut")]
        public bool IsLockedOut { get; set; }

        [JsonProperty("lastLoginDate")]
        public DateTime? LastLoginDate { get; set; }

        [JsonProperty("criticalReferenceCount")]
        public int CriticalReferenceCount { get; set; }

        [JsonProperty("canDelete")]
        public bool CanDelete => CriticalReferenceCount == 0;
    }
}
