using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class AppointmentRepository : IAppointmentRepository
{
    private readonly ApplicationDbContext _context;

    public AppointmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// The appointments of one specialist on one day, earliest first, with the patient and the care treatment.
    /// Cancelled appointments are left out.
    /// </summary>
    public async Task<List<Appointment>> GetPlanningAsync(int specialistId, DateOnly date)
    {
        var day = date.ToDateTime(TimeOnly.MinValue);

        return await _context.Appointments
            .Include(a => a.TimeSlot)
            .Include(a => a.Patient)
            .Include(a => a.Referral).ThenInclude(r => r.CareTreatment)
            .Where(a => a.TimeSlot.EmployeeId == specialistId
                && a.TimeSlot.Date == day
                && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.TimeSlot.StartTime)
            .ToListAsync();
    }
}
