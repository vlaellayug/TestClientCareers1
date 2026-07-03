namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Represents a job URL
    /// </summary>
    public interface IJobUrl
    {
        string? Culture { get; set; }

        bool IsDefault { get; set; }

        string Url { get; set; }
    }
}