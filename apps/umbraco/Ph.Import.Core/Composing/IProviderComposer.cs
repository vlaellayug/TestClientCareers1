namespace Ph.Import.Core.Composing
{
    /// <summary>
    /// Interface that defines a provider composer
    /// </summary>
    public interface IProviderComposer
    {
        void Compose(IUmbracoBuilder builder);
    }
}
