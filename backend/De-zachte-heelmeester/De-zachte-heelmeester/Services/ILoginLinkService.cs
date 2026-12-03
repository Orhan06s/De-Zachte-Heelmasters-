namespace De_zachte_heelmeester.Services;

public interface ILoginLinkService
{
    Task<string> CreateLinkAsync(string userId);
    Task SendLinkAsync(string userId, string email, string verifyUrl);
    Task<LoginLinkResult> VerifyLinkAsync(string token);
}