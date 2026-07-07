using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DemoFactory.Functions.Services;

/// <summary>Minimal HS256 JWT issue/validate (no external dependency).</summary>
public class TokenService
{
    private readonly byte[] _key;
    private const int ExpiryHours = 24 * 7;

    public TokenService()
    {
        var secret = Environment.GetEnvironmentVariable("JWT_SECRET");
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
            secret = "dev-only-insecure-secret-change-me-please-32ch"; // overridden in Azure via app setting
        _key = Encoding.UTF8.GetBytes(secret);
    }

    public string Issue(string userId, string email, string? displayName)
    {
        var now = DateTimeOffset.UtcNow;
        var header = new { alg = "HS256", typ = "JWT" };
        var payload = new Dictionary<string, object?>
        {
            ["sub"] = userId,
            ["email"] = email,
            ["name"] = displayName,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = now.AddHours(ExpiryHours).ToUnixTimeSeconds()
        };

        var headerB64 = B64Url(JsonSerializer.SerializeToUtf8Bytes(header));
        var payloadB64 = B64Url(JsonSerializer.SerializeToUtf8Bytes(payload));
        var signature = Sign($"{headerB64}.{payloadB64}");
        return $"{headerB64}.{payloadB64}.{signature}";
    }

    /// <summary>Validates the token and returns the user id (sub), or null if invalid/expired.</summary>
    public string? ValidateAndGetUserId(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 3) return null;

            var expectedSig = Sign($"{parts[0]}.{parts[1]}");
            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(expectedSig), Encoding.ASCII.GetBytes(parts[2])))
                return null;

            var payloadJson = Encoding.UTF8.GetString(FromB64Url(parts[1]));
            using var doc = JsonDocument.Parse(payloadJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("exp", out var exp) &&
                exp.GetInt64() < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                return null;

            return root.TryGetProperty("sub", out var sub) ? sub.GetString() : null;
        }
        catch
        {
            return null;
        }
    }

    private string Sign(string data)
    {
        using var hmac = new HMACSHA256(_key);
        return B64Url(hmac.ComputeHash(Encoding.ASCII.GetBytes(data)));
    }

    private static string B64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromB64Url(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; }
        return Convert.FromBase64String(s);
    }
}
