namespace De_zachte_heelmeester.Services;

public interface ILoginCodeService
{
    Task<string> CreateCodeAsync(string userId);
    Task SendCodeAsync(string userId, string email);
    Task<LoginCodeStatus> VerifyCodeAsync(string userId, string code);
}