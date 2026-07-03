namespace Ph.Ats.WorkdayDirect.Models
{
    public sealed class WorkdayPayPlan
    {
        public WorkdayField? PayPlanReference { get; set; }

        public int? Amount { get; set; }

        public double? MinValue { get; set; }

        public double? MaxValue { get; set; }

        public string? Currency { get; set; }

        public string? Frequency { get; set; }

        public string? Plan { get; set; }

        public string? PayRange { get; set; }
    }
}
