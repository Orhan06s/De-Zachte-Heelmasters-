using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

public interface IPatientAccessService
{
    Task<List<PatientAccessResponse>?> ListAsync(string patientUserId);
    Task<AccessResult> GrantAsync(string patientUserId, int employeeId);
    Task<AccessResult> RevokeAsync(string patientUserId, int employeeId);
    Task<bool> CanAccessAsync(string specialistUserId, string patientUserId);
}
