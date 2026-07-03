using Ph.BasePackage.Core;

namespace Ph.Ats.MockAts.Models
{
    /// <summary>
    /// A dummy job vacancy
    /// </summary>
    /// <remarks>
    public sealed class FakeVacancy : INewContent, ISourceChangeSignal
    {
        /// <summary>
        /// The unique identifier field used for comparisons etc.
        /// </summary>
        public string Identifier => this.Id;

        /// <summary>
        /// Maps the mock ATS&apos;s <see cref="UpdateDate"/> (or, when unset, <see cref="CreateDate"/>) onto the
        /// shared <see cref="ISourceChangeSignal.SourceUpdatedAt"/> the summary-skip pipeline reads. Returning
        /// <c>null</c> when both are default forces a detail fetch — same convention the Ashby/iCIMS adapters use.
        /// </summary>
        DateTimeOffset? ISourceChangeSignal.SourceUpdatedAt
        {
            get
            {
                if (this.UpdateDate is { } updated && updated != default)
                {
                    return new DateTimeOffset(DateTime.SpecifyKind(updated, DateTimeKind.Utc), TimeSpan.Zero);
                }

                if (this.CreateDate != default)
                {
                    return new DateTimeOffset(DateTime.SpecifyKind(this.CreateDate, DateTimeKind.Utc), TimeSpan.Zero);
                }

                return null;
            }
        }

        public FakeLocation[] Locations { get; set; } = [];

        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string Title { get; set; } = "[Job Title]";

        public string? Title_Es { get; set; }

        public string Type { get; set; } = string.Empty;

        public FakeTeam[] Teams { get; set; } = [];

        public string Description { get; set; } = string.Empty;

        public string? Description_Es { get; set; }

        public string? AdditionalDescription { get; set; }

        public DateTime CreateDate { get; set; } = DateTime.Today;

        public DateTime? UpdateDate { get; set; }

        public DateTime? DueDate { get; set; }

        public string? WorkPattern { get; set; }

        public string? Division { get; set; }

        public string ApplicationUrl { get; set; } = string.Empty;

        public Salary? Salary { get; set; }

        public string? AdditionalText { get; set; }

        public string? QuestionsRaw { get; set; }

        public bool IsDeleted { get; set; } = false;
    }

    public sealed class FakeTeam
    {
        public string Name { get; set; } = string.Empty;

        public string SubTeam { get; set; } = string.Empty;

        public override string ToString() => !string.IsNullOrEmpty(SubTeam) ? $"{Name}, {SubTeam}" : Name;
    }

    public sealed class FakeLocation
    {
        public string Country { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public string Region { get; set; } = string.Empty;

        public ILatLng? Point { get; set; }

        public override string ToString() => $"{City},{Region},{Country}";
    }

    public class Salary
    {
        public double? MinValue { get; set; }

        public double? MaxValue { get; set; }

        public string? Currency { get; set; }

        public string? Period { get; set; }

        public string? Description { get; set; }
    }
}
