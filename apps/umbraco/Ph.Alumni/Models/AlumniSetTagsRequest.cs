namespace Ph.Alumni.Models;

/// <summary>
/// Request body for replacing an alumni's tag set. Unknown / orphaned keys
/// are filtered out by the service before persistence.
/// </summary>
public sealed class AlumniSetTagsRequest
{
    public Guid[]? TagKeys { get; set; }
}
