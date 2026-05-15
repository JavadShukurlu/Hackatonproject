using System.Security.Cryptography;
using OtpNet;
using BackHackaton.Application.Common.Interfaces;

namespace BackHackaton.Infrastructure.Services;

public class TwoFactorService : ITwoFactorService
{
    public string GenerateSecretKey()
    {
        var key = KeyGeneration.GenerateRandomKey(20);
        return Base32Encoding.ToString(key);
    }

    public string GetQrCodeUri(string email, string secretKey, string issuer)
    {
        var encodedIssuer = Uri.EscapeDataString(issuer);
        var encodedEmail = Uri.EscapeDataString(email);
        var encodedSecret = Uri.EscapeDataString(secretKey);
        return $"otpauth://totp/{encodedIssuer}:{encodedEmail}?secret={encodedSecret}&issuer={encodedIssuer}&algorithm=SHA1&digits=6&period=30";
    }

    public bool ValidateTotp(string secretKey, string code)
    {
        try
        {
            var keyBytes = Base32Encoding.ToBytes(secretKey);
            var totp = new Totp(keyBytes);
            return totp.VerifyTotp(code.Trim(), out _, new VerificationWindow(1, 1));
        }
        catch
        {
            return false;
        }
    }

    public string GenerateBackupCode()
    {
        var bytes = new byte[5];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToHexString(bytes).ToLower();
    }

    public IEnumerable<string> GenerateBackupCodes(int count = 8)
        => Enumerable.Range(0, count).Select(_ => GenerateBackupCode());
}
