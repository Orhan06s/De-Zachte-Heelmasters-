using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface ILoginCodeRepository
{
    Task AddAsync(LoginCode code);
    Task<LoginCode?> GetLatestAsync(string userId);
    Task AddFailedAttemptAsync(int loginCodeId);
    Task<bool> TryMarkAsUsedAsync(int loginCodeId, DateTime usedAt, int maxFailedAttempts);
}