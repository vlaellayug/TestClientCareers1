namespace Ph.Auth.Configuration
{
    /// <summary>
    /// Configuration section keys consumed by the SSO providers. The shape of these keys is
    /// part of the public contract with appsettings.json and must not change without a config
    /// migration.
    /// </summary>
    internal static class SsoConfigurationKeys
    {
        public const string ClientSsoRoot = "ClientSSO";
        public const string PhCreativeAzureSso = "PhCreative:AzureSSO";

        public const string Okta = ClientSsoRoot + ":Okta";

        public const string Microsoft = ClientSsoRoot + ":Microsoft";

        public const string JumpCloud = ClientSsoRoot + ":JumpCloud";

        public const string CredentialsSuffix = ":Credentials";
    }
}
