using System.Security.Cryptography;
using System.Text;

namespace InvoiceX.Api.Security;

public sealed class ApiKeyHasher(IConfiguration configuration)
{
    private readonly byte[] _pepper = Encoding.UTF8.GetBytes(
        configuration["Security:ApiKeyPepper"] ?? throw new InvalidOperationException("Security:ApiKeyPepper is required."));

    public string Hash(string apiKey)
    {
        using var hmac = new HMACSHA256(_pepper);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(apiKey)));
    }

    public string Generate()
    {
        return "invx_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
