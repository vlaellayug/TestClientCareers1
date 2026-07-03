using System.Globalization;
using System.Text;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;

namespace Ph.Azure.Search.Services;

/// <summary>
/// Used to build OData filter strings for Azure AI Search in a safe and composable way. Provides methods for appending various types of filter clauses, including comparisons, boolean checks, date ranges, geographic distance filters, and collection-based filters. 
/// The builder maintains internal state to manage logical operators between clauses and ensures proper formatting and escaping of values.
/// </summary>
public sealed class SearchFilterBuilder : ISearchFilterBuilder
{
    private const string AndOperator = "and";
    private const string OrOperator = "or";

    private static readonly HashSet<string> ComparisonOperators = new(StringComparer.Ordinal)
    {
        "eq", "ne", "gt", "lt", "ge", "le"
    };

    private static readonly HashSet<string> LogicalOperators = new(StringComparer.Ordinal)
    {
        AndOperator, OrOperator
    };

    private static readonly HashSet<string> LambdaOperators = new(StringComparer.Ordinal)
    {
        "any", "all"
    };

    private readonly StringBuilder _builder = new();
    private bool _isFirstClause = true;
    private string _nextJoinOperator = AndOperator;

    public ISearchFilterBuilder And()
    {
        _nextJoinOperator = AndOperator;
        return this;
    }

    public ISearchFilterBuilder Or()
    {
        _nextJoinOperator = OrOperator;
        return this;
    }

    public ISearchFilterBuilder AppendFilter(string field, string? value, string filterOperator = "eq", bool ignoreIfEmpty = true)
    {
        if (ignoreIfEmpty && string.IsNullOrWhiteSpace(value))
        {
            return this;
        }

        return AppendComparison(field, filterOperator, value);
    }

    public ISearchFilterBuilder AppendEqualsFilter(string field, string? value, bool ignoreIfEmpty = true)
        => AppendFilter(field, value, "eq", ignoreIfEmpty);

    public ISearchFilterBuilder AppendBoolean(string field, bool? boolean)
    {
        if (!boolean.HasValue)
        {
            return this;
        }

        return AppendComparison(field, "eq", boolean.Value);
    }

    public ISearchFilterBuilder AppendDateRange(string field, DateTimeOffset date, string filterOperator = "gt")
        => AppendComparison(field, filterOperator, date);

    public ISearchFilterBuilder AppendLatLng(string field, ILatLng latLng, double radius, DistanceUnit distanceUnit = DistanceUnit.Kilometers)
    {
        ArgumentNullException.ThrowIfNull(latLng);
        ValidateFieldPath(field);

        if (radius < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be a non-negative value.");
        }

        var radiusInKilometers = ToKilometers(radius, distanceUnit);

        AppendJoinOperatorIfNeeded();
        _builder.AppendFormat(
            CultureInfo.InvariantCulture,
            "geo.distance({0}, geography'POINT({1} {2})') le {3}",
            field,
            latLng.Longitude,
            latLng.Latitude,
            radiusInKilometers);

        ResetJoinOperator();
        return this;
    }

    public ISearchFilterBuilder AppendLatLngNestedList(string field, string innerField, ILatLng latLng, double radius, DistanceUnit distanceUnit = DistanceUnit.Kilometers)
    {
        ArgumentNullException.ThrowIfNull(latLng);
        ValidateFieldPath(field);
        ValidateFieldPath(innerField);

        if (radius < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be a non-negative value.");
        }

        var radiusInKilometers = ToKilometers(radius, distanceUnit);

        AppendJoinOperatorIfNeeded();
        _builder.AppendFormat(
            CultureInfo.InvariantCulture,
            "{0}/any(loc: geo.distance(loc/{1}, geography'POINT({2} {3})') le {4})",
            field,
            innerField,
            latLng.Longitude,
            latLng.Latitude,
            radiusInKilometers);

        ResetJoinOperator();
        return this;
    }

    public ISearchFilterBuilder AppendList<T>(string field, IEnumerable<T> criteria, string filterOperator = OrOperator)
    {
        ValidateFieldPath(field);
        ValidateLogicalOperator(filterOperator);

        var items = criteria?.ToList();
        if (items is null || items.Count == 0)
        {
            return this;
        }

        AppendJoinOperatorIfNeeded();
        _builder.Append('(');
        _builder.Append(string.Join(
            $" {filterOperator} ",
            items.Select(item => $"{field} eq {ToFilterLiteral(item)}")));
        _builder.Append(')');

        ResetJoinOperator();
        return this;
    }

    /// <summary>
    /// Uses search.in for string collections to reduce filter size.
    /// </summary>
    public ISearchFilterBuilder AppendSearchIn(string field, IEnumerable<string> criteria, string delimiter = ",")
    {
        ValidateFieldPath(field);

        if (string.IsNullOrEmpty(delimiter) || delimiter.Length != 1)
        {
            throw new ArgumentException("Delimiter must be a single character.", nameof(delimiter));
        }

        var items = criteria?
            .Where(static x => !string.IsNullOrWhiteSpace(x))
            .Select(static x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (items is null || items.Count == 0)
        {
            return this;
        }

        if (items.Any(x => x.Contains(delimiter, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"One or more values contain the delimiter '{delimiter}'.", nameof(criteria));
        }

        AppendJoinOperatorIfNeeded();
        _builder.AppendFormat(
            CultureInfo.InvariantCulture,
            "search.in({0}, '{1}', '{2}')",
            field,
            EscapeStringLiteral(string.Join(delimiter, items)),
            EscapeStringLiteral(delimiter));

        ResetJoinOperator();
        return this;
    }

    public ISearchFilterBuilder AppendNestedList(string outerField, string? innerField, IEnumerable<string> criteria, string matchOperator = "any", string filterOperator = OrOperator)
    {
        ValidateFieldPath(outerField);
        ValidateLambdaOperator(matchOperator);
        ValidateLogicalOperator(filterOperator);

        var items = criteria?
            .Where(static x => !string.IsNullOrWhiteSpace(x))
            .ToList();

        if (items is null || items.Count == 0)
        {
            return this;
        }

        if (!string.IsNullOrWhiteSpace(innerField))
        {
            ValidateFieldPath(innerField!);
        }

        AppendJoinOperatorIfNeeded();
        _builder.Append('(');
        _builder.Append($"{outerField}/{matchOperator}(x: ");
        _builder.Append(string.Join(
            $" {filterOperator} ",
            items.Select(item =>
                string.IsNullOrWhiteSpace(innerField)
                    ? $"x eq {ToFilterLiteral(item)}"
                    : $"x/{innerField} eq {ToFilterLiteral(item)}")));
        _builder.Append("))");

        ResetJoinOperator();
        return this;
    }

    public ISearchFilterBuilder AppendArrayList(string field, IEnumerable<string> criteria, string matchOperator = "any", string filterOperator = OrOperator)
        => AppendNestedList(field, null, criteria, matchOperator, filterOperator);

    /// <summary>
    /// Appends a validated raw fragment. Prefer typed helpers where possible.
    /// </summary>
    public ISearchFilterBuilder AppendRaw(string filterFragment)
    {
        if (string.IsNullOrWhiteSpace(filterFragment))
        {
            return this;
        }

        AppendJoinOperatorIfNeeded();
        _builder.Append(filterFragment);
        ResetJoinOperator();
        return this;
    }

    public string ToFilterString() => _builder.ToString();

    public override string ToString() => ToFilterString();

    public ISearchFilterBuilder Reset()
    {
        _builder.Clear();
        _isFirstClause = true;
        _nextJoinOperator = AndOperator;
        return this;
    }

    private SearchFilterBuilder AppendComparison(string field, string filterOperator, object? value)
    {
        ValidateFieldPath(field);
        ValidateComparisonOperator(filterOperator);

        AppendJoinOperatorIfNeeded();
        _builder.Append('(');
        _builder.Append(field);
        _builder.Append(' ');
        _builder.Append(filterOperator);
        _builder.Append(' ');
        _builder.Append(ToFilterLiteral(value));
        _builder.Append(')');

        ResetJoinOperator();
        return this;
    }

    private void AppendJoinOperatorIfNeeded()
    {
        if (!_isFirstClause)
        {
            _builder.Append(' ');
            _builder.Append(_nextJoinOperator);
            _builder.Append(' ');
        }

        _isFirstClause = false;
    }

    private void ResetJoinOperator() => _nextJoinOperator = AndOperator;

    private static double ToKilometers(double radius, DistanceUnit distanceUnit) =>
        distanceUnit switch
        {
            DistanceUnit.Kilometers => radius,
            DistanceUnit.Miles => radius * 1.60934d,
            DistanceUnit.Meters => radius / 1000d,
            _ => throw new ArgumentOutOfRangeException(nameof(distanceUnit), distanceUnit, "Unsupported distance unit.")
        };

    private static string ToFilterLiteral(object? value) =>
        value switch
        {
            null => "null",
            string s => $"'{EscapeStringLiteral(s)}'",
            bool b => b ? "true" : "false",
            byte or sbyte or short or ushort or int or uint or long or ulong
                => Convert.ToString(value, CultureInfo.InvariantCulture)!,
            float or double or decimal
                => Convert.ToString(value, CultureInfo.InvariantCulture)!,
            DateTimeOffset dto
                => dto.ToString("O", CultureInfo.InvariantCulture),
            DateTime dt
                => (dt.Kind == DateTimeKind.Unspecified
                    ? new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc))
                    : new DateTimeOffset(dt)).ToString("O", CultureInfo.InvariantCulture),
            Guid g
                => g.ToString(),
            Enum e
                => Convert.ToInt64(e, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
            _ => $"'{EscapeStringLiteral(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty)}'"
        };

    private static string EscapeStringLiteral(string text) => text.Replace("'", "''", StringComparison.Ordinal);

    private static void ValidateFieldPath(string field)
    {
        if (string.IsNullOrWhiteSpace(field))
        {
            throw new ArgumentException("Field path cannot be null, empty, or whitespace.", nameof(field));
        }

        foreach (var c in field)
        {
            if (!(char.IsLetterOrDigit(c) || c is '_' or '/'))
            {
                throw new ArgumentException(
                    $"Field path '{field}' contains invalid character '{c}'. Allowed characters are letters, digits, '_' and '/'.",
                    nameof(field));
            }
        }
    }

    private static void ValidateComparisonOperator(string filterOperator)
    {
        if (!ComparisonOperators.Contains(filterOperator))
        {
            throw new ArgumentException(
                $"Unsupported comparison operator '{filterOperator}'. Allowed values: {string.Join(", ", ComparisonOperators)}.",
                nameof(filterOperator));
        }
    }

    private static void ValidateLogicalOperator(string logicalOperator)
    {
        if (!LogicalOperators.Contains(logicalOperator))
        {
            throw new ArgumentException(
                $"Unsupported logical operator '{logicalOperator}'. Allowed values: {string.Join(", ", LogicalOperators)}.",
                nameof(logicalOperator));
        }
    }

    private static void ValidateLambdaOperator(string lambdaOperator)
    {
        if (!LambdaOperators.Contains(lambdaOperator))
        {
            throw new ArgumentException(
                $"Unsupported lambda operator '{lambdaOperator}'. Allowed values: {string.Join(", ", LambdaOperators)}.",
                nameof(lambdaOperator));
        }
    }
}