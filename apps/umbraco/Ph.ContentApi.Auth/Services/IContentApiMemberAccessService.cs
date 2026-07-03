using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Security;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Service for checking member access to protected content.
/// </summary>
public interface IContentApiMemberAccessService
{
    /// <summary>
    /// Check if the current member has access to the specified content.
    /// </summary>
    Task<PublicAccessStatus> MemberHasAccessToAsync(IPublishedContent content);

    /// <summary>
    /// Filter a collection of content items to only those accessible by the current member.
    /// Used by Query and Search endpoints to silently exclude protected content.
    /// </summary>
    Task<List<IPublishedContent>> FilterAccessibleContentAsync(IEnumerable<IPublishedContent> contents);

    /// <summary>
    /// Whether member authentication is enabled.
    /// </summary>
    bool IsEnabled { get; }
}
