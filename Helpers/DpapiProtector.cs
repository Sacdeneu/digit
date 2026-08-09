using System.Security.Cryptography;
using System.Text;

namespace Digit.Helpers;

/// <summary>
/// Encrypts secrets (e.g. GitLab Personal Access Tokens) at rest using Windows DPAPI,
/// scoped to the current Windows user. Never persist the plaintext value.
/// </summary>
public static class DpapiProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Digit.GitLab.v1");

    public static string Protect(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return string.Empty;
        var bytes = Encoding.UTF8.GetBytes(plainText);
        var protectedBytes = ProtectedData.Protect(bytes, Entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    public static string Unprotect(string encrypted)
    {
        if (string.IsNullOrEmpty(encrypted)) return string.Empty;
        try
        {
            var protectedBytes = Convert.FromBase64String(encrypted);
            var bytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (Exception)
        {
            // Token was encrypted by a different user/machine or is corrupt - treat as unusable.
            return string.Empty;
        }
    }
}
