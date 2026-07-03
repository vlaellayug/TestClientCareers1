using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class SuccessFactorsCertificateConfigTests
    {
        [TestMethod]
        public void Validator_AcceptsCertificatePemSettingKey()
        {
            var result = new SuccessFactorsConfigValidator().Validate(null, CreateConfig(oauth =>
            {
                oauth.CertificatePemSettingKey = "SuccessFactors:OAuth:CertificatePem";
            }));

            Assert.IsTrue(result.Succeeded);
        }

        [TestMethod]
        public void Validator_AcceptsCertificatePemPathFallback()
        {
            var result = new SuccessFactorsConfigValidator().Validate(null, CreateConfig(oauth =>
            {
                oauth.CertificatePemPath = "SAP/sf-oauth-combined.pem";
            }));

            Assert.IsTrue(result.Succeeded);
        }

        [TestMethod]
        public void Validator_RejectsOAuthWithoutCertificateSource()
        {
            var result = new SuccessFactorsConfigValidator().Validate(null, CreateConfig(_ => { }));

            Assert.IsFalse(result.Succeeded);
            Assert.Contains("CertificatePemSettingKey", string.Join(" ", result.Failures ?? []));
        }

        [TestMethod]
        public async Task GenerateAssertionAsync_UsesCertificatePemSettingKeyBeforePath()
        {
            var fileService = new FakeFileSettingsService();
            var config = CreateConfig(oauth =>
            {
                oauth.CertificatePemSettingKey = "SuccessFactors:OAuth:CertificatePem";
                oauth.CertificatePemPath = "missing.pem";
            });

            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(e => e.ContentRootPath).Returns(AppContext.BaseDirectory);
            using MemoryCache cache = new(new MemoryCacheOptions());
            var service = new SuccessFactorsSamlAssertionService(Options.Create(config), environment.Object, cache, fileService);

            await Assert.ThrowsExactlyAsync<System.Security.Cryptography.CryptographicException>(
                () => service.GenerateAssertionAsync(new Uri("https://example.com/oauth/token")));

            Assert.AreEqual("SuccessFactors:OAuth:CertificatePem", fileService.LastRequestedKey);
        }

        [TestMethod]
        public async Task IntegrationChecks_UsesCertificatePemSettingKeyWithoutPath()
        {
            var config = CreateConfig(oauth =>
            {
                oauth.CertificatePemSettingKey = "SuccessFactors:OAuth:CertificatePem";
            });

            using var provider = new ServiceCollection().AddHttpClient().BuildServiceProvider();
            var service = new SuccessFactorsIntegrationChecksService(
                Options.Create(config),
                new StubTokenService(),
                CreateRestClient(config),
                provider.GetRequiredService<IHttpClientFactory>(),
                Mock.Of<ISuccessFactorsSamlAssertionService>());

            var checks = await service.GetIntegrationChecksAsync();

            Assert.IsTrue(checks.Any(check => check.Name == "OAuth Cert PEM Setting Key" && check.Status == IntegrationStatus.Success));
        }

        private static SuccessFactorsConfig CreateConfig(Action<OAuth> configureOAuth)
        {
            var config = new SuccessFactorsConfig
            {
                ApiBaseUri = new Uri("https://api.example.com/odata/v2/"),
                AuthType = SapAuthType.OAuth,
                OAuth = new OAuth
                {
                    CompanyId = "company",
                    ClientId = "client",
                    CertificatePassword = "password",
                    AssertionIssuer = "issuer",
                    AssertionSubjectNameId = "subject",
                    AssertionAudience = "audience"
                }
            };

            configureOAuth(config.OAuth);
            return config;
        }

        private sealed class FakeFileSettingsService : IDatabaseFileSettingsService
        {
            public string? LastRequestedKey { get; private set; }

            public Task<DatabaseFileSetting?> GetCurrentFileAsync(string id, CancellationToken cancellationToken = default)
            {
                LastRequestedKey = id;
                return Task.FromResult<DatabaseFileSetting?>(new DatabaseFileSetting
                {
                    Id = id,
                    Env = 'A',
                    FileName = "invalid.pem",
                    ContentType = "application/x-pem-file",
                    ContentLength = 11,
                    Sha256Hash = string.Empty,
                    Content = "not a pem"u8.ToArray()
                });
            }

            public Task<DatabaseFileSetting?> GetFileAsync(string id, char env, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task<DatabaseFileSettingSaveResult> SaveFileAsync(DatabaseFileSettingSave setting, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }
        }

        private static SuccessFactorsRestClient CreateRestClient(SuccessFactorsConfig config)
        {
            return new SuccessFactorsRestClient(
                new HttpClient(new StubHttpMessageHandler()) { BaseAddress = config.ApiBaseUri },
                NullLogger<SuccessFactorsRestClient>.Instance,
                Options.Create(config),
                new StubTokenService());
        }

        private sealed class StubTokenService : OAuthTokenServiceBase
        {
            public StubTokenService() : base(new MemoryCache(new MemoryCacheOptions()))
            {
            }

            public override Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
            {
                IAccessToken token = new OAuthToken
                {
                    Token = "token",
                    StatusCode = 200,
                    DateCreated = DateTimeOffset.Now,
                    Expires = DateTimeOffset.Now.AddMinutes(5)
                };

                return Task.FromResult(token);
            }
        }

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
                {
                    Content = new StringContent("{}")
                });
            }
        }
    }
}
