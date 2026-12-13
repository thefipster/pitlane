using System.Security.Cryptography;
using System.Text;

namespace Pitlane.Application.Access;

/// <summary>
/// The optional single password protecting the app (<c>PITLANE_PASSWORD</c>).
/// Unset or blank means the app is open; otherwise every request needs a login with this password.
/// </summary>
public sealed class AccessPassword
{
    private readonly byte[]? _hash;

    private AccessPassword(byte[]? hash) => _hash = hash;

    /// <summary>True when a password is configured and visitors must log in.</summary>
    public bool IsRequired => _hash is not null;

    /// <summary>Creates the gate from the configured value; null, empty or whitespace-only disables it.</summary>
    public static AccessPassword FromConfiguration(string? configured) =>
        new(string.IsNullOrWhiteSpace(configured) ? null : Hash(configured));

    /// <summary>
    /// Checks a login attempt in constant time. Both sides are hashed first so the comparison
    /// also doesn't leak the password's length. Always false when no password is configured.
    /// </summary>
    public bool Verify(string? attempt)
    {
        if (_hash is null)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(_hash, Hash(attempt ?? string.Empty));
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
