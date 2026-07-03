using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents a workday field with its ID, name, and value.
    /// </summary>
    public sealed class WorkdayField : IEquatable<WorkdayField>, IComparable<WorkdayField>
    {
        private string? _description;

        /// <summary>
        /// Populates the field with the given ID, name, and value.
        /// </summary>
        /// <param name="wid">The WID</param>
        /// <param name="name">The type name</param>
        /// <param name="value">The value of the type</param>
        public WorkdayField(string wid, string name, string value)
        {
            this.Id = wid;
            this.Name = name;
            this.Value = value;
        }

        public WorkdayField(IDList idlist, string typeName)
        {
            this.Id = idlist.ID.TryGetWid(out string? wid) ? wid : throw new InvalidOperationException($"Could not find a WID in {nameof(idlist)} for {typeName}");
            this.Name = typeName;
            this.Value = idlist.ID.GetValueOrDefault(typeName);
        }

        public static WorkdayField? Create(IDList? idlist, string typeName)
        {
            return idlist != null ? new WorkdayField(idlist, typeName) : null;
        }

        /// <summary>
        /// Gets the WID of the field
        /// </summary>
        public string Id { get; private set; }

        /// <summary>
        /// Gets the field type name
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Gets the field type value
        /// </summary>
        public string Value { get; private set; }

        /// <summary>
        /// Gets the stable key identifier for the field, which is the Value if it is not null or empty, otherwise it is the Id.
        /// </summary>
        public string KeyId => !string.IsNullOrEmpty(Value) ? Value : Id;

        /// <summary>
        /// Gets or sets the description. Returns the Value field when it is null or empty.
        /// </summary>
        public string Description
        {
            get
            {
                // If _description is null or an empty string, return Value, otherwise, return _description.
                return string.IsNullOrEmpty(_description) ? Value : _description;
            }
            set
            {
                _description = value;
            }
        }

        public override string ToString() => $"{Id}: {Name} - {Value} '{Description}'";

        /// <summary>
        /// Indicates whether the current object is equal to another object of the same type.
        /// </summary>
        /// <param name="other">An object to compare with this object.</param>
        /// <returns>true if the current object is equal to the <paramref name="other">other</paramref> parameter; otherwise, false.</returns>
        public bool Equals(WorkdayField? other)
        {
            // If parameter is null, return false.
            if (other is null)
            {
                return false;
            }

            // Optimization for a common success case.
            if (ReferenceEquals(this, other))
            {
                return true;
            }

            // If run-time types are not exactly the same, return false.
            if (this.GetType() != other.GetType())
            {
                return false;
            }

            // Return true if the Id fields match.
            return Id == other.Id;
        }

        /// <summary>
        /// Determines whether the specified object is equal to the current object.
        /// </summary>
        /// <param name="obj">The object to compare with the current object.</param>
        /// <returns>true if the specified object is equal to the current object; otherwise, false.</returns>
        public override bool Equals(object? obj)
        {
            // If parameter is null, return false.
            // Also check if the obj is not of the correct type.
            if (obj is not WorkdayField otherWorkdayField)
            {
                return false;
            }

            return Equals(otherWorkdayField);
        }

        /// <summary>
        /// Serves as the default hash function.
        /// </summary>
        /// <returns>A hash code for the current object.</returns>
        public override int GetHashCode()
        {
            // If Id is null, use 0. Otherwise, use the hash code of the Id.
            return Id?.GetHashCode() ?? 0;
        }

        /// <summary>
        /// Implements the equality operator.
        /// </summary>
        public static bool operator ==(WorkdayField? left, WorkdayField? right)
        {
            if (left is null)
            {
                return right is null;
            }
            return left.Equals(right);
        }

        /// <summary>
        /// Implements the inequality operator.
        /// </summary>
        public static bool operator !=(WorkdayField? left, WorkdayField? right)
        {
            return !(left == right);
        }

        /// <summary>
        /// Compares the current instance with another object of the same type and returns an integer that indicates
        /// whether the current instance precedes, follows, or occurs in the same position in the sort order as the other object.
        /// </summary>
        /// <param name="other">An object to compare with this instance.</param>
        /// <returns>
        /// A value that indicates the relative order of the objects being compared. The return value has these meanings:
        /// <list type="table">
        /// <listheader><term>Value</term><description>Meaning</description></listheader>
        /// <item><term>Less than zero</term><description>This instance precedes <paramref name="other"/> in the sort order.</description></item>
        /// <item><term>Zero</term><description>This instance occurs in the same position in the sort order as <paramref name="other"/>.</description></item>
        /// <item><term>Greater than zero</term><description>This instance follows <paramref name="other"/> in the sort order.</description></item>
        /// </list>
        /// </returns>
        public int CompareTo(WorkdayField? other)
        {
            // If 'other' is null, this instance is greater.
            if (other is null)
            {
                return 1;
            }

            // Use the default string comparison for the Id.
            // String.Compare handles nulls appropriately (null sorts before any string).
            return string.Compare(this.Id, other.Id, StringComparison.OrdinalIgnoreCase);
        }
    }
}
