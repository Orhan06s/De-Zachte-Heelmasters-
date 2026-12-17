namespace De_zachte_heelmeester.Services;

public interface IPlanningService
{
    Task<PlanningResult> GetPlanningAsync(string userId, DateOnly date);
}
