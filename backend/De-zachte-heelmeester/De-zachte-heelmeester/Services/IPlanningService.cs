using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

public interface IPlanningService
{
    Task<PlanningResult> GetPlanningAsync(string userId, DateOnly date);
    Task<List<AgendaItemResponse>> GetAgendasAsync(DateOnly date);
}
