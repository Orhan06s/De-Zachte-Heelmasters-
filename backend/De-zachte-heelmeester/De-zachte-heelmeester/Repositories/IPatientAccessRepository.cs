using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface IPatientAccessRepository
{
    Task<List<PatientAccessResponse>> AvailableAsync();
    Task<bool> IsSpecialistAsync(int employeeId);
    Task<List<PatientAccessResponse>> ListAsync(string bsn);
    Task GrantAsync(string bsn, int employeeId);
    Task RevokeAsync(string bsn, int employeeId);
    Task<bool> CanAccessAsync(string bsn, string specialistUserId);
    Task<List<string>> GetAccessibleBsnsAsync(string specialistUserId);
}
