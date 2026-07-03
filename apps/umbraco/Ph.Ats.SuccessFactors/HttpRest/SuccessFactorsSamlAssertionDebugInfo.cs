namespace Ph.Ats.SuccessFactors.HttpRest
{
    public sealed record SuccessFactorsSamlAssertionDebugInfo(
        string Issuer,
        string SubjectNameId,
        string Audience,
        string Recipient,
        string NameIdFormat,
        int LifetimeMinutes,
        int ClockSkewMinutes,
        string CertificatePemPath,
        bool UsesStaticAssertion
    );
}
