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

    private static string Format(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
}
