using System.ComponentModel.DataAnnotations;

namespace Ph.Alumni.Models;

/// <summary>
/// Detail shape for the back-office admin surface. Length caps mirror the
/// hdAlumni column widths so oversized input fails at model binding with a
/// clear 400 instead of throwing later in the DAL update.
/// </summary>
public sealed class AlumniDetailDto
{
    public int Id { get; set; }
    public Guid Key { get; set; }
    [MaxLength(256)] public string Email { get; set; } = string.Empty;
    [MaxLength(128)] public string? FirstName { get; set; }
    [MaxLength(128)] public string? LastName { get; set; }
    [MaxLength(256)] public string? LastPosition { get; set; }
    [MaxLength(256)] public string? Location { get; set; }
    [MaxLength(8000)] public string? Biography { get; set; }
    [MaxLength(1000)] public string? VideoUrl { get; set; }
    [MaxLength(1000)] public string? LinkUrl { get; set; }
    [MaxLength(256)] public string? Department { get; set; }
    [MaxLength(64)] public string? LastEmployedDate { get; set; }
    [MaxLength(16)] public string? PreferredCulture { get; set; }
    [MaxLength(8000)] public string? Reason { get; set; }
    public byte Status { get; set; }
    public int FailedAttempts { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? LastLoginAt { get; set; }
}
