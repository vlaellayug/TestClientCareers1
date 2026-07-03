namespace Ph.Alumni.Models;

/// <summary>
/// Wire shape of an alumni tag. <see cref="Key"/> is the Umbraco content key
/// of the <c>alumniTag</c> node; <see cref="Name"/> is the label resolved in
/// the request culture (falls back to the default language).
/// </summary>
public sealed class AlumniTagDto
{
    public Guid Key { get; set; }
    public string Name { get; set; } = string.Empty;
}
