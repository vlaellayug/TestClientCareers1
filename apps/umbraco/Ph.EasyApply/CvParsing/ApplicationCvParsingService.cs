using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.EasyApply.CvParsing;

public sealed class ApplicationCvParsingService : IApplicationCvParsingService
{
    private const int MaxFileSizeBytes = 10 * 1024 * 1024;

    private readonly IApplicationCvParser parser;
    private readonly FeaturesConfig featuresConfig;

    public ApplicationCvParsingService(IApplicationCvParser parser, IOptions<FeaturesConfig> featuresConfig)
    {
        this.parser = parser;
        this.featuresConfig = featuresConfig.Value;
    }

    public Task<ApplicationCvParseResult> ParseAsync(ApplicationCvParseRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.FileStream);

        var provider = ResolveProvider(request.Provider);

        var normalizedRequest = new ApplicationCvParseRequest
        {
            FileStream = request.FileStream,
            FileName = request.FileName,
            ContentType = request.ContentType,
            LanguageCode = request.LanguageCode,
            Provider = provider
        };

        return parser.ParseAsync(normalizedRequest, ct);
    }

    public async Task<ApplicationCvParseResult> ParseBase64Async(ApplicationCvParseBase64Request request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Base64))
        {
            throw new CvParsingValidationException("No base64 CV content supplied.");
        }

        var base64 = StripDataUrlPrefix(request.Base64);

        if (!TryGetDecodedLength(base64, out var decodedLength))
        {
            throw new CvParsingValidationException("The supplied file content is not valid base64.");
        }

        if (decodedLength <= 0)
        {
            throw new CvParsingValidationException("The supplied file content is empty.");
        }

        if (decodedLength > MaxFileSizeBytes)
        {
            throw new CvParsingValidationException($"File too large - max size is {MaxFileSizeBytes / (1024 * 1024)} MB.");
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(base64);
        }
        catch (FormatException ex)
        {
            throw new CvParsingValidationException("The supplied file content is not valid base64.", ex);
        }

        await using var stream = new MemoryStream(bytes, writable: false);

        return await ParseAsync(new ApplicationCvParseRequest
        {
            FileStream = stream,
            FileName = request.FileName,
            ContentType = request.ContentType,
            LanguageCode = request.LanguageCode,
            Provider = request.Provider
        }, ct);
    }

    private ApplicationFormProvider? ResolveProvider(ApplicationFormProvider? provider)
    {
        if (provider is not null && provider != ApplicationFormProvider.None)
        {
            return provider;
        }

        return featuresConfig.ApplicationFormProvider == ApplicationFormProvider.None
            ? null
            : featuresConfig.ApplicationFormProvider;
    }

    private static string StripDataUrlPrefix(string base64)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(base64);

        base64 = base64.Trim();

        const string marker = "base64,";
        var delimiterIndex = base64.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        return delimiterIndex >= 0
            ? base64[(delimiterIndex + marker.Length)..].Trim()
            : base64;
    }

    private static bool TryGetDecodedLength(string base64, out int decodedLength)
    {
        decodedLength = 0;

        if (string.IsNullOrWhiteSpace(base64))
        {
            return false;
        }

        base64 = base64.Trim();

        if (base64.Length % 4 != 0)
        {
            return false;
        }

        int padding = 0;
        if (base64.EndsWith("==", StringComparison.Ordinal))
        {
            padding = 2;
        }
        else if (base64.EndsWith("=", StringComparison.Ordinal))
        {
            padding = 1;
        }

        decodedLength = (base64.Length / 4) * 3 - padding;
        return decodedLength >= 0;
    }
}