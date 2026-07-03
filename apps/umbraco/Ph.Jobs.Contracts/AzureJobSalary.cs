using System.Diagnostics.CodeAnalysis;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Represents an optional job salary
    /// </summary>
    public class AzureJobSalary
    {
        /// <summary>
        /// The minumum salary value
        /// </summary>
        public double? MinValue { get; set; }

        /// <summary>
        /// The maximum salary value
        /// </summary>
        public double? MaxValue { get; set; }

        /// <summary>
        /// The salary currency code (eg. USD)
        /// </summary>
        public string? Currency { get; set; }

        /// <summary>
        /// The period the salary is paid eg. Annual
        /// </summary>
        public string? Period { get; set; }

        /// <summary>
        /// A free-text description of salary
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets whether a <see cref="MinValue"/> is set that is greater than zero
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MinValue))]
        public bool HasMinValue() => this.MinValue.HasValue && this.MinValue > 0;

        /// <summary>
        /// Gets whether a <see cref="MaxValue"/> is set that is greater than zero
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MaxValue))]
        public bool HasMaxValue() => this.MaxValue.HasValue && this.MaxValue > 0;

        /// <summary>
        /// Gets whether either a min or max salary value has been set that is greater than zero
        /// </summary>
        /// <returns>True if either have a value; otherwise false</returns>
        public bool HasAnyValue() => this.HasMinValue() || this.HasMaxValue();

        public override string ToString() => $"{Currency} {MinValue} - {MaxValue}";
    }
}
