using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using System.Globalization;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// Makes the planning of the logged-in specialist for one day.
/// </summary>
public class PlanningService : IPlanningService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IAppointmentRepository _appointmentRepository;

    public PlanningService(IEmployeeRepository employeeRepository, IAppointmentRepository appointmentRepository)
    {
        _employeeRepository = employeeRepository;
        _appointmentRepository = appointmentRepository;
    }

    public async Task<PlanningResult> GetPlanningAsync(string userId, DateOnly date)
    {
        var specialist = await _employeeRepository.GetByUserIdAsync(userId);
        if (specialist == null)
        {
            return new PlanningResult(false, new List<PlanningItemResponse>());
        }

        var appointments = await _appointmentRepository.GetPlanningAsync(specialist.EmployeeId, date);
        var items = appointments
            .Select(a => new PlanningItemResponse(
                Format(a.TimeSlot.StartTime),
                Format(a.TimeSlot.EndTime),
                $"{a.Patient.FirstName} {a.Patient.LastName}".Trim(),
                a.Referral.CareCode,
                a.Referral.CareTreatment.Description,
                a.PatientBSN))
            .ToList();

        return new PlanningResult(true, items);
    }

    /// <summary>
    /// AFS-05: the appointments of all specialists on one day, for the employee.
    /// </summary>
    public async Task<List<AgendaItemResponse>> GetAgendasAsync(DateOnly date)
    {
        var appointments = await _appointmentRepository.GetAgendasAsync(date);
        return appointments
            .Select(a => new AgendaItemResponse(
                a.AppointmentId,
                a.TimeSlot.EmployeeId,
                a.TimeSlot.Employee.Name,
                Format(a.TimeSlot.StartTime),
                Format(a.TimeSlot.EndTime),
                NameOrBsn(a.Patient),
                a.Referral.CareCode))
            .ToList();
    }

    // A patient who registered himself has no name, then the employee sees the BSN
    private static string NameOrBsn(Patient patient)
    {
        var name = $"{patient.FirstName} {patient.LastName}".Trim();
        return name.Length > 0 ? name : patient.BSN;
    }

    private static string Format(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
}
