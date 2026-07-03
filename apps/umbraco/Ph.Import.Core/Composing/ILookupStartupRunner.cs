namespace Ph.Import.Core.Composing
{
    /// <summary>
    /// Kicks off look-up generation at start-up
    /// </summary>
    public interface ILookupStartupRunner
    {
        string ImportName { get; }  // e.g. "Azure Search" / "Google Talent Solutions"

        Task RunAsync(CancellationToken cancellationToken);
    }
}
