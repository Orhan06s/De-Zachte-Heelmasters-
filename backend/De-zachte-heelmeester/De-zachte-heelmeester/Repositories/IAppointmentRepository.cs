using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface IAppointmentRepository
{
    Task<List<Appointment>> GetPlanningAsync(int specialistId, DateOnly date);
}
