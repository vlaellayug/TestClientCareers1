namespace Ph.Alumni.Models;

/// <summary>
/// Request body for replacing an alumni's historical-team set. Unknown /
/// orphaned keys are filtered out by the service before persistence.
/// </summary>
public sealed class AlumniSetHistoricalTeamsRequest
{
    public Guid[]? TeamKeys { get; set; }
}
