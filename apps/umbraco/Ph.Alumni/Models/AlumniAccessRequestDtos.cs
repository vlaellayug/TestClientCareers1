using System.ComponentModel.DataAnnotations;

namespace Ph.Alumni.Models;

/// <summary>Body of <c>POST /alumni/access-requests</c>.</summary>
public sealed class AlumniAccessRequestSubmitDto
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(128)]
    public string? FirstName { get; set; }

    [MaxLength(128)]
    public string? LastName { get; set; }

    [MaxLength(256)]
    public string? LastPosition { get; set; }

    [MaxLength(256)]
    public string? Department { get; set; }

    /// <summary>ISO-8601 date string (yyyy-MM-dd) from the front-end date input.</summary>
    [MaxLength(32)]
    public string? LastEmployedDate { get; set; }

    [MaxLength(2000)]
    public string? Reason { get; set; }
}
    
/// <summary>Shape returned to the back-office Access Requests queue.</summary>
public sealed record AlumniAccessRequestListItemDto(
    Guid Key,
    string Email,
    string? FirstName,
    string? LastName,
    string? LastPosition,
    string? Reason,
    DateTime CreatedAt);
