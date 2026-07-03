using Microsoft.Extensions.Options;

namespace Ph.Ats.SuccessFactors.Config
{
    /// <summary>
    /// Used to validate SuccessFactorsConfig settings on startup (see <see cref="RestComposer"/>)"/>
    /// </summary>
    public class SuccessFactorsConfigValidator : IValidateOptions<SuccessFactorsConfig>
    {
        private const string Root = "PhCreative:SuccessFactors";

        public ValidateOptionsResult Validate(string? name, SuccessFactorsConfig o)
        {
            var errors = new List<string>();

            if (o.AuthType == SapAuthType.NotSet)
            {
                return ValidateOptionsResult.Success;
            }

            // Always validate these
            if (o.ApiBaseUri is null || !o.ApiBaseUri.IsAbsoluteUri)
                errors.Add($"{Root}:ApiBaseUri must be a valid absolute URI.");

            if (o.AuthType == SapAuthType.NotSet)
                errors.Add($"{Root}:AuthType must be set (ApiKey, BasicAuth, OAuth, OIDC).");

            // Conditional validation
            switch (o.AuthType)
            {
                case SapAuthType.ApiKey:
                    if (string.IsNullOrWhiteSpace(o.ApiKeyAuth?.ApiKey))
                        errors.Add($"{Root}:ApiKeyAuth:ApiKey must be configured when AuthType=ApiKey.");
                    break;

                case SapAuthType.BasicAuth:
                    if (string.IsNullOrWhiteSpace(o.BasicAuth?.Username))
                        errors.Add($"{Root}:BasicAuth:Username must be configured when AuthType=BasicAuth.");
                    if (string.IsNullOrWhiteSpace(o.BasicAuth?.Password))
                        errors.Add($"{Root}:BasicAuth:Password must be configured when AuthType=BasicAuth.");
                    break;

                case SapAuthType.OAuth:
                    if (string.IsNullOrWhiteSpace(o.OAuth?.CompanyId))
                        errors.Add($"{Root}:OAuth:CompanyId must be configured when AuthType=OAuth.");
                    if (string.IsNullOrWhiteSpace(o.OAuth?.ClientId))
                        errors.Add($"{Root}:OAuth:ClientId must be configured when AuthType=OAuth.");
                    if (string.IsNullOrWhiteSpace(o.OAuth?.SamlAssertion))
                    {
                        if (string.IsNullOrWhiteSpace(o.OAuth?.CertificatePemSettingKey) && string.IsNullOrWhiteSpace(o.OAuth?.CertificatePemPath))
                            errors.Add($"{Root}:OAuth:CertificatePemSettingKey or {Root}:OAuth:CertificatePemPath must be configured when OAuth:SamlAssertion is not provided.");
                        if (string.IsNullOrWhiteSpace(o.OAuth?.CertificatePassword))
                            errors.Add($"{Root}:OAuth:CertificatePassword must be configured when OAuth:SamlAssertion is not provided.");
                        if (string.IsNullOrWhiteSpace(o.OAuth?.AssertionIssuer))
                            errors.Add($"{Root}:OAuth:AssertionIssuer must be configured when OAuth:SamlAssertion is not provided.");
                        if (string.IsNullOrWhiteSpace(o.OAuth?.AssertionSubjectNameId))
                            errors.Add($"{Root}:OAuth:AssertionSubjectNameId must be configured when OAuth:SamlAssertion is not provided.");
                        if (string.IsNullOrWhiteSpace(o.OAuth?.AssertionAudience))
                            errors.Add($"{Root}:OAuth:AssertionAudience must be configured when OAuth:SamlAssertion is not provided.");
                    }
                    break;

                case SapAuthType.OIDC:
                    if (string.IsNullOrWhiteSpace(o.OIDCAuth?.ClientId))
                        errors.Add($"{Root}:OIDCAuth:ClientId must be configured when AuthType=OIDC.");
                    if (string.IsNullOrWhiteSpace(o.OIDCAuth?.ClientSecret))
                        errors.Add($"{Root}:OIDCAuth:ClientSecret must be configured when AuthType=OIDC.");
                    break;
            }

            return errors.Count > 0 ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
        }
    }
}
