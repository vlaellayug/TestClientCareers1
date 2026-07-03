using Ph.BasePackage.Core;
using Ph.BasePackage.Models;

namespace Ph.Azure.Search.Services
{

    /// <summary>
    /// Defines a fluent builder for constructing Azure AI Search OData filter strings.
    /// </summary>
    /// <remarks>
    /// This interface is intended to support safe, composable construction of filter expressions
    /// such as equality checks, boolean filters, date comparisons, geographic distance filters,
    /// and collection-based filters.
    /// </remarks>
    public interface ISearchFilterBuilder
    {
        /// <summary>
        /// Sets the join operator for the next appended clause to <c>and</c>.
        /// </summary>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder And();

        /// <summary>
        /// Sets the join operator for the next appended clause to <c>or</c>.
        /// </summary>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder Or();

        /// <summary>
        /// Appends a comparison filter for a string field.
        /// </summary>
        /// <param name="field">The Azure Search field name or field path.</param>
        /// <param name="value">The value to compare against.</param>
        /// <param name="filterOperator">
        /// The comparison operator to use, such as <c>eq</c>, <c>ne</c>, <c>gt</c>, <c>lt</c>, <c>ge</c>, or <c>le</c>.
        /// </param>
        /// <param name="ignoreIfEmpty">
        /// When <see langword="true"/>, the clause is skipped if <paramref name="value"/> is null, empty, or whitespace.
        /// </param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendFilter(string field, string? value, string filterOperator = "eq", bool ignoreIfEmpty = true);

        /// <summary>
        /// Appends an equality filter for a string field.
        /// </summary>
        /// <param name="field">The Azure Search field name or field path.</param>
        /// <param name="value">The value to compare against.</param>
        /// <param name="ignoreIfEmpty">
        /// When <see langword="true"/>, the clause is skipped if <paramref name="value"/> is null, empty, or whitespace.
        /// </param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendEqualsFilter(string field, string? value, bool ignoreIfEmpty = true);

        /// <summary>
        /// Appends a boolean equality filter.
        /// </summary>
        /// <param name="field">The Azure Search field name or field path.</param>
        /// <param name="boolean">The boolean value to compare against. If null, no clause is appended.</param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendBoolean(string field, bool? boolean);

        /// <summary>
        /// Appends a date comparison filter.
        /// </summary>
        /// <param name="field">The Azure Search field name or field path.</param>
        /// <param name="date">The date value to compare against.</param>
        /// <param name="filterOperator">
        /// The comparison operator to use, such as <c>gt</c>, <c>ge</c>, <c>lt</c>, or <c>le</c>.
        /// </param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendDateRange(string field, DateTimeOffset date, string filterOperator = "gt");

        /// <summary>
        /// Appends a geographic distance filter using <c>geo.distance</c>.
        /// </summary>
        /// <param name="field">The Azure Search field name or field path containing the geography point.</param>
        /// <param name="latLng">The latitude and longitude of the search origin.</param>
        /// <param name="radius">The search radius.</param>
        /// <param name="distanceUnit">The unit used for <paramref name="radius"/>.</param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendLatLng(string field, ILatLng latLng, double radius, DistanceUnit distanceUnit = DistanceUnit.Kilometers);

        /// <summary>
        /// Appends a geographic distance filter against a nested collection using <c>any</c>.
        /// </summary>
        /// <param name="field">The Azure Search collection field name or field path.</param>
        /// <param name="innerField">The nested field within the collection item that contains the geography point.</param>
        /// <param name="latLng">The latitude and longitude of the search origin.</param>
        /// <param name="radius">The search radius.</param>
        /// <param name="distanceUnit">The unit used for <paramref name="radius"/>.</param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendLatLngNestedList(string field, string innerField, ILatLng latLng, double radius, DistanceUnit distanceUnit = DistanceUnit.Kilometers);

        /// <summary>
        /// Appends a grouped filter for a list of values on the same field.
        /// </summary>
        /// <typeparam name="T">The value type of the criteria.</typeparam>
        /// <param name="field">The Azure Search field name or field path.</param>
        /// <param name="criteria">The list of values to match against.</param>
        /// <param name="filterOperator">
        /// The logical operator used between generated clauses, typically <c>or</c> or <c>and</c>.
        /// </param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendList<T>(string field, IEnumerable<T> criteria, string filterOperator = "or");

        /// <summary>
        /// Appends a <c>search.in(...)</c> filter for a string field.
        /// </summary>
        /// <param name="field">The Azure Search field name or field path.</param>
        /// <param name="criteria">The string values to include in the search list.</param>
        /// <param name="delimiter">
        /// The single-character delimiter used to join values inside the generated <c>search.in</c> expression.
        /// </param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendSearchIn(string field, IEnumerable<string> criteria, string delimiter = ",");

        /// <summary>
        /// Appends a grouped nested collection filter using <c>any</c> or <c>all</c>.
        /// </summary>
        /// <param name="outerField">The Azure Search collection field name or field path.</param>
        /// <param name="innerField">
        /// The field within each collection element to compare. If null, the collection item itself is compared.
        /// </param>
        /// <param name="criteria">The values to match against.</param>
        /// <param name="matchOperator">The collection operator to use, typically <c>any</c> or <c>all</c>.</param>
        /// <param name="filterOperator">
        /// The logical operator used between generated nested clauses, typically <c>or</c> or <c>and</c>.
        /// </param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendNestedList(string outerField, string? innerField, IEnumerable<string> criteria, string matchOperator = "any", string filterOperator = "or");

        /// <summary>
        /// Appends a grouped filter for a collection of primitive values.
        /// </summary>
        /// <param name="field">The Azure Search collection field name or field path.</param>
        /// <param name="criteria">The values to match against.</param>
        /// <param name="matchOperator">The collection operator to use, typically <c>any</c> or <c>all</c>.</param>
        /// <param name="filterOperator">
        /// The logical operator used between generated nested clauses, typically <c>or</c> or <c>and</c>.
        /// </param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder AppendArrayList(string field, IEnumerable<string> criteria, string matchOperator = "any", string filterOperator = "or");

        /// <summary>
        /// Appends a raw filter fragment directly to the builder.
        /// </summary>
        /// <param name="filterFragment">
        /// The raw filter fragment to append. This should already be valid Azure Search OData filter syntax.
        /// </param>
        /// <returns>The current builder instance for fluent chaining.</returns>
        /// <remarks>
        /// Use this method sparingly. Prefer typed helper methods where possible to avoid malformed filters
        /// and to ensure values are escaped correctly.
        /// </remarks>
        ISearchFilterBuilder AppendRaw(string filterFragment);

        /// <summary>
        /// Builds and returns the current filter string.
        /// </summary>
        /// <returns>The completed Azure Search filter string.</returns>
        string ToFilterString();

        /// <summary>
        /// Clears all clauses and resets the builder to its initial state.
        /// </summary>
        /// <returns>The current builder instance for fluent chaining.</returns>
        ISearchFilterBuilder Reset();
    }
}