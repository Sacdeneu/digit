using System.Security.Cryptography;
using System.Text;

namespace Digit.Helpers;

public static class GravatarHelper
{
    public static string GetAvatarUrl(string email, int size = 40)
    {
        if (string.IsNullOrWhiteSpace(email)) return string.Empty;

        var hash = CreateMd5(email.Trim().ToLowerInvariant());
        return $"https://www.gravatar.com/avatar/{hash}?s={size}&d=404"; // Return 404 if no image so we can fallback
    }

    private static string CreateMd5(string input)
    {
        using var md5 = MD5.Create();
        var inputBytes = Encoding.ASCII.GetBytes(input);
        var hashBytes = md5.ComputeHash(inputBytes);

        var sb = new StringBuilder();
        for (int i = 0; i < hashBytes.Length; i++)
        {
            sb.Append(hashBytes[i].ToString("x2"));
        }
        return sb.ToString();
    }
}
