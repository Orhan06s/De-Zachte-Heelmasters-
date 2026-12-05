using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface ILoginLinkRepository
{
    Task AddAsync(LoginLink link);
    Task<LoginLink?> GetByTokenHashAsync(string tokenHash);
    Task<bool> TryMarkAsUsedAsync(int loginLinkId, DateTime usedAt);
}