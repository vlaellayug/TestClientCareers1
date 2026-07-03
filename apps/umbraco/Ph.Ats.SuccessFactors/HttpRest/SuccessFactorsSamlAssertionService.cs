using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;

namespace Ph.Ats.SuccessFactors.HttpRest
{
    /// <summary>
    /// Generates a signed SAML 2.0 bearer assertion for the SuccessFactors OAuth token flow.
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/generating-saml-assertion?locale=en-US
    /// </remarks>
    public sealed class SuccessFactorsSamlAssertionService : ISuccessFactorsSamlAssertionService
    {
        private const string SamlAssertionNamespace = "urn:oasis:names:tc:SAML:2.0:assertion";
        private readonly SuccessFactorsConfig config;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IMemoryCache memoryCache;
        private readonly IDatabaseFileSettingsService? databaseFileSettingsService;

        public SuccessFactorsSamlAssertionService(IOptions<SuccessFactorsConfig> config, IWebHostEnvironment webHostEnvironment, IMemoryCache memoryCache, IDatabaseFileSettingsService? databaseFileSettingsService = null)
        {
            this.config = config.Value;
            this.webHostEnvironment = webHostEnvironment;
            this.memoryCache = memoryCache;
            this.databaseFileSettingsService = databaseFileSettingsService;
        }

        public string GenerateAssertion(Uri tokenUri)
        {
            return GenerateAssertionAsync(tokenUri).GetAwaiter().GetResult();
        }

        public async Task<string> GenerateAssertionAsync(Uri tokenUri, CancellationToken cancellationToken = default)
        {
            var oauth = config.OAuth;
            var now = DateTimeOffset.UtcNow;
            var assertionId = "_" + Guid.NewGuid().ToString("N");
            var recipient = oauth.GetResolvedAssertionRecipient(config.ApiBaseUri);

            var notBefore = now.AddMinutes(-Math.Abs(oauth.AssertionClockSkewMinutes));
            var notOnOrAfter = now.AddMinutes(Math.Max(1, oauth.AssertionLifetimeMinutes));

            var doc = new XmlDocument
            {
                PreserveWhitespace = true
            };

            var assertion = doc.CreateElement("saml2", "Assertion", SamlAssertionNamespace);
            assertion.SetAttribute("ID", assertionId);
            assertion.SetAttribute("Version", "2.0");
            assertion.SetAttribute("IssueInstant", ToSamlDateTime(now));
            doc.AppendChild(assertion);

            assertion.AppendChild(CreateElement(doc, "saml2", "Issuer", SamlAssertionNamespace, oauth.AssertionIssuer));

            var subject = doc.CreateElement("saml2", "Subject", SamlAssertionNamespace);
            assertion.AppendChild(subject);

            var nameId = CreateElement(doc, "saml2", "NameID", SamlAssertionNamespace, oauth.AssertionSubjectNameId);
            nameId.SetAttribute("Format", oauth.AssertionNameIdFormat);
            subject.AppendChild(nameId);

            var subjectConfirmation = doc.CreateElement("saml2", "SubjectConfirmation", SamlAssertionNamespace);
            subjectConfirmation.SetAttribute("Method", "urn:oasis:names:tc:SAML:2.0:cm:bearer");
            subject.AppendChild(subjectConfirmation);

            var subjectConfirmationData = doc.CreateElement("saml2", "SubjectConfirmationData", SamlAssertionNamespace);
            subjectConfirmationData.SetAttribute("Recipient", recipient);
            subjectConfirmationData.SetAttribute("NotOnOrAfter", ToSamlDateTime(notOnOrAfter));
            subjectConfirmation.AppendChild(subjectConfirmationData);

            var conditions = doc.CreateElement("saml2", "Conditions", SamlAssertionNamespace);
            conditions.SetAttribute("NotBefore", ToSamlDateTime(notBefore));
            conditions.SetAttribute("NotOnOrAfter", ToSamlDateTime(notOnOrAfter));
            assertion.AppendChild(conditions);

            var audienceRestriction = doc.CreateElement("saml2", "AudienceRestriction", SamlAssertionNamespace);
            conditions.AppendChild(audienceRestriction);
            audienceRestriction.AppendChild(CreateElement(doc, "saml2", "Audience", SamlAssertionNamespace, oauth.AssertionAudience));

            var attributeStatement = doc.CreateElement("saml2", "AttributeStatement", SamlAssertionNamespace);
            assertion.AppendChild(attributeStatement);

            var apiKeyAttribute = doc.CreateElement("saml2", "Attribute", SamlAssertionNamespace);
            apiKeyAttribute.SetAttribute("Name", "api_key");
            attributeStatement.AppendChild(apiKeyAttribute);

            var apiKeyAttributeValue = CreateElement(doc, "saml2", "AttributeValue", SamlAssertionNamespace, oauth.ClientId);
            apiKeyAttribute.AppendChild(apiKeyAttributeValue);

            var certificate = await GetCachedCertificateAsync(oauth, cancellationToken);
            SignAssertion(doc, assertion, assertionId, certificate);

            return doc.OuterXml;
        }

        public SuccessFactorsSamlAssertionDebugInfo GetDebugInfo(Uri tokenUri)
        {
            var oauth = config.OAuth;
            var recipient = oauth.GetResolvedAssertionRecipient(config.ApiBaseUri);

            return new SuccessFactorsSamlAssertionDebugInfo(
                oauth.AssertionIssuer,
                oauth.AssertionSubjectNameId,
                oauth.AssertionAudience,
                recipient,
                oauth.AssertionNameIdFormat,
                oauth.AssertionLifetimeMinutes,
                oauth.AssertionClockSkewMinutes,
                GetCertificateSource(),
                !string.IsNullOrWhiteSpace(oauth.SamlAssertion));
        }

        private static void SignAssertion(XmlDocument doc, XmlElement assertion, string assertionId, X509Certificate2 certificate)
        {
            // Use the cached certificate, but still dispose of the RSA instance created for this specific operation
            using RSA? rsa = certificate.GetRSAPrivateKey() ?? throw new InvalidOperationException("The configured SuccessFactors OAuth certificate does not contain an RSA private key.");

            var signedXml = new SignedXml(assertion)
            {
                SigningKey = rsa
            };

            signedXml.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
            signedXml.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;

            var reference = new Reference
            {
                Uri = "#" + assertionId,
                DigestMethod = SignedXml.XmlDsigSHA256Url
            };

            reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
            reference.AddTransform(new XmlDsigExcC14NTransform());

            signedXml.AddReference(reference);

            var keyInfo = new KeyInfo();
            keyInfo.AddClause(new KeyInfoX509Data(certificate));
            signedXml.KeyInfo = keyInfo;

            signedXml.ComputeSignature();

            var signature = signedXml.GetXml();
            var issuer = assertion["Issuer", SamlAssertionNamespace];

            if (issuer?.NextSibling != null)
            {
                assertion.InsertAfter(doc.ImportNode(signature, true), issuer);
            }
            else
            {
                assertion.AppendChild(doc.ImportNode(signature, true));
            }
        }

        public string GetFullPemPath()
        {
            var path = config.OAuth.CertificatePemPath;

            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidOperationException("No OAuth.CertificatePemPath configured");

            // If the path is absolute (e.g., C:\... or /etc/...), return it.
            // Otherwise, combine it with the Content Root.
            var fullPath = Path.IsPathRooted(path) ? path : webHostEnvironment.MapFromAppParent(path);

            return fullPath;
        }

        private string GetCertificateSource()
        {
            var settingKey = config.OAuth.CertificatePemSettingKey;

            if (!string.IsNullOrWhiteSpace(settingKey))
            {
                return settingKey;
            }

            return GetFullPemPath();
        }

        private async Task<X509Certificate2> GetCachedCertificateAsync(OAuth oauth, CancellationToken cancellationToken)
        {
            var settingKey = oauth.CertificatePemSettingKey;
            var cacheKey = !string.IsNullOrWhiteSpace(settingKey)
                ? $"HD:SuccessFactorsCert:Db:{settingKey}"
                : $"HD:SuccessFactorsCert:File:{GetFullPemPath()}";

            return (await memoryCache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);

                if (!string.IsNullOrWhiteSpace(settingKey))
                {
                    if (databaseFileSettingsService == null)
                    {
                        throw new InvalidOperationException("A database file settings service is required when OAuth.CertificatePemSettingKey is configured.");
                    }

                    var file = await databaseFileSettingsService.GetCurrentFileAsync(settingKey, cancellationToken);

                    if (file == null)
                    {
                        throw new FileNotFoundException("The configured SuccessFactors OAuth PEM database file setting could not be found.", settingKey);
                    }

                    var pem = Encoding.UTF8.GetString(file.Content);
                    return X509Certificate2.CreateFromEncryptedPem(pem, pem, oauth.CertificatePassword);
                }

                var pemPath = GetFullPemPath();

                if (!System.IO.File.Exists(pemPath))
                {
                    throw new FileNotFoundException("The configured SuccessFactors OAuth PEM file could not be found.", pemPath);
                }

                return X509Certificate2.CreateFromEncryptedPemFile(pemPath, oauth.CertificatePassword, pemPath);
            }))!;
        }

        private static XmlElement CreateElement(XmlDocument doc, string prefix, string localName, string ns, string innerText)
        {
            var element = doc.CreateElement(prefix, localName, ns);
            element.InnerText = innerText;
            return element;
        }

        private static string ToSamlDateTime(DateTimeOffset value)
        {
            return value.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
        }
    }
}
