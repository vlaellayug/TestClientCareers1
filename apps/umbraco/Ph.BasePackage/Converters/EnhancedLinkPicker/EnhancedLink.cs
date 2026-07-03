using System;
using System.Collections.Generic;
using Umbraco.Cms.Core.Models;

namespace Ph.BasePackage.Converters.EnhancedLinkPicker
{
    /// <summary>
    /// An Umbraco <see cref="Link"/> paired with a configurable set of extra field values.
    /// Output of <see cref="EnhancedLinkPickerConverter"/>.
    /// </summary>
    public sealed class EnhancedLink
    {
        /// <summary>
        /// Field keys that would collide with <c>LinkItem</c>'s own serialized properties and are
        /// therefore never accepted as configurable field keys (compared case-insensitively).
        /// Keep in sync with <c>RESERVED_KEYS</c> in <c>fields.prevalue.controller.js</c>.
        /// </summary>
        public static readonly IReadOnlySet<string> ReservedFieldKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "route", "queryString", "title", "target", "destinationId", "destinationType", "linkType"
            };

        /// <summary>Gets or sets the resolved Umbraco link.</summary>
        public Link Link { get; set; } = null!;

        /// <summary>
        /// Gets or sets the configured field values, keyed by field key (e.g. "buttonType").
        /// Null/empty when no fields are set. Values are strings for dropdown fields;
        /// <c>object?</c> leaves room for future multi-value field types.
        /// </summary>
        public Dictionary<string, object?>? Fields { get; set; }
    }
}
