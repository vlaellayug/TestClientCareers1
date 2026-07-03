using Microsoft.AspNetCore.Http;

namespace Ph.Alumni.Api;

/// <summary>
/// Picks the first culture out of the request's <c>Accept-Language</c>
/// header, stripping the optional <c>;q=</c> weight. Returns null when the
/// header is missing, empty, or fails the BCP-47 shape check below so
/// callers can fall back to a stored preference or the site default.
/// </summary>
internal static class AcceptLanguage
{
    /// <summary>
    /// Hard cap matching the <c>hdAlumni.PreferredCulture</c> column
    /// (<c>nvarchar(16)</c>). Real BCP-47 tags are well below this; anything
    /// longer is junk that would otherwise hit the DB and blow up on insert.
    /// </summary>
    private const int MaxLength = 16;

    public static string? FirstOrDefault(HttpRequest request)
    {
        var header = request.Headers.AcceptLanguage.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        // Accept-Language is a comma-separated, weighted list — first entry
        // is the highest priority. e.g. "pt-BR,pt;q=0.9,en-US;q=0.8".
        var first = header.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(first))
        {
            return null;
        }
        var trimmed = first.Split(';')[0].Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > MaxLength || !IsBcp47Shape(trimmed))
        {
            return null;
        }
        return trimmed;
    }

    /// <summary>
    /// Cheap shape check: ASCII letters, digits, and hyphens only. Catches
    /// garbage like script/markup injection without trying to be a full
    /// BCP-47 parser. Real language tags (e.g. <c>en</c>, <c>en-US</c>,
    /// <c>zh-Hant-TW</c>) all pass.
    /// </summary>
    private static bool IsBcp47Shape(string value)
    {
        foreach (var c in value)
        {
            if (!(char.IsAsciiLetterOrDigit(c) || c == '-'))
            {
                return false;
            }
        }
        return true;
    }
}
