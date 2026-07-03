namespace Ph.Ats.SuccessFactors.HttpRest
{
    public interface ISuccessFactorsSamlAssertionService
    {
        string GenerateAssertion(Uri tokenUri);

        Task<string> GenerateAssertionAsync(Uri tokenUri, CancellationToken cancellationToken = default);

        SuccessFactorsSamlAssertionDebugInfo GetDebugInfo(Uri tokenUri);

        string GetFullPemPath();
    }
}
