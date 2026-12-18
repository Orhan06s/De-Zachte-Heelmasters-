using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;

namespace De_zachte_heelmeester.Services;

public class PatientAccessService(IPatientRepository patients, IPatientAccessRepository access) : IPatientAccessService
{
    public async Task<List<PatientAccessResponse>?> ListAsync(string patientUserId)
    {
        var patient = await patients.GetByUserIdAsync(patientUserId);
        return patient == null ? null : await access.ListAsync(patient.BSN);
    }

    public async Task<AccessResult> GrantAsync(string patientUserId, int employeeId)
    {
        var patient = await patients.GetByUserIdAsync(patientUserId);
        if (patient == null) return AccessResult.PatientNotFound;
        if (!await access.IsSpecialistAsync(employeeId)) return AccessResult.InvalidSpecialist;
        await access.GrantAsync(patient.BSN, employeeId);
        return AccessResult.Success;
    }

    public async Task<AccessResult> RevokeAsync(string patientUserId, int employeeId)
    {
        var patient = await patients.GetByUserIdAsync(patientUserId);
        if (patient == null) return AccessResult.PatientNotFound;
        await access.RevokeAsync(patient.BSN, employeeId);
        return AccessResult.Success;
    }

    public async Task<bool> CanAccessAsync(string specialistUserId, string patientUserId)
    {
        var patient = await patients.GetByUserIdAsync(patientUserId);
        return patient != null && await access.CanAccessAsync(patient.BSN, specialistUserId);
    }
}
