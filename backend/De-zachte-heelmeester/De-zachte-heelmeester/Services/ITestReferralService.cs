namespace De_zachte_heelmeester.Services;

public interface ITestReferralService
{
    Task AddReferralsIfNeededAsync(string userId);
}