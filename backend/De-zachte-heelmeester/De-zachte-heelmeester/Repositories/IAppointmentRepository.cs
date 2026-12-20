using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface IAppointmentRepository
{
    Task<List<Appointment>> GetPlanningAsync(int specialistId, DateOnly date);
    Task<List<Appointment>> GetAgendasAsync(DateOnly date);
    Task<List<Appointment>> GetByPatientBsnAsync(string bsn);
    Task<Appointment?> GetByIdAsync(int appointmentId);
    Task<bool> HasAppointmentAsync(string patientBsn, string specialistUserId);
    Task SaveChangesAsync();
}
