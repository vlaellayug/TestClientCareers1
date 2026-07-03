namespace Ph.Import.Core.Composing
{
    /// <summary>
    /// Represents a possible ATS provider
    /// </summary>
    /// <remarks>
    /// This is used instead of the Umbraco IComposer interface for ATS provider implementations
    /// </remarks>
    public interface IAtsProviderComposer : IProviderComposer
    {
    }
}