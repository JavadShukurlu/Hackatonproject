namespace BackHackaton.Application.Common.Interfaces;

public interface ITwoFactorService
{
    string GenerateSecretKey();
    string GetQrCodeUri(string email, string secretKey, string issuer);
    bool ValidateTotp(string secretKey, string code);
    string GenerateBackupCode();
    IEnumerable<string> GenerateBackupCodes(int count = 8);
}
