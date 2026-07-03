using System;
using System.Collections.Generic;

namespace Ph.ContentApi.Auth.Abstractions.Access;

/// <summary>
/// Per-request slot populated by whichever credential validator authenticated
/// the caller during a password-grant. The token endpoint reads it to build
/// the issued principal explicitly, instead of re-querying member stores by
/// username (which is ambiguous when an Umbraco member and an alumni share
/// the same email).
/// </summary>
public interface IAuthenticatedPrincipalContextAccessor
{
    AuthenticatedPrincipalContext? Current { get; set; }
}

/// <summary>
/// Identity stamp captured at the moment the credential check succeeded.
/// <see cref="Kind"/> is one of the <see cref="PrincipalKinds"/> values and
/// disambiguates which store the principal came from.
/// </summary>
public sealed record AuthenticatedPrincipalContext(
    string Kind,
    Guid Key,
    string Username,
    string Email,
    string? DisplayName,
    IReadOnlyList<string> Roles);
