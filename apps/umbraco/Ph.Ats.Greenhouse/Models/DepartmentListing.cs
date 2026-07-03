using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model that stores the listing of department data
    /// </summary>
    public class DepartmentListing
    {
        [JsonPropertyName("departments")]
        public IEnumerable<Department> Departments { get; set; } = [];

        public bool HasDepartments => Departments != null && Departments.Any();
    }
}
