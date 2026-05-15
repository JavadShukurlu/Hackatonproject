namespace BackHackaton.Domain.Enums;

public enum ActivityType
{
    Login = 0,
    Logout = 1,
    Register = 2,
    PasswordChanged = 3,
    ProfileUpdated = 4,
    FileUploaded = 5,
    MessageSent = 6,
    TwoFactorEnabled = 7,
    TwoFactorDisabled = 8,
    TokenRefreshed = 9
}
