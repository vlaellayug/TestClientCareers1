namespace Ph.Alumni.Auth;

/// <summary>
/// Abstraction over <see cref="DateTime.UtcNow"/> so token-expiry and
/// lockout windows can be tested deterministically.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
