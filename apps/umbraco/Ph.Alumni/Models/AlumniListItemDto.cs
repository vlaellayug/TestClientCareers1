namespace Ph.Alumni.Models;

public sealed class AlumniListItemDto
{
    public int Id { get; set; }
    public Guid Key { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? LastPosition { get; set; }
    public byte Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
