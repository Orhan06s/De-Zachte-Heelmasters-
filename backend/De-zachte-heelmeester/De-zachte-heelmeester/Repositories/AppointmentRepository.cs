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

    /// <summary>
    /// AFS-05: the appointments of all specialists on one day, per specialist and earliest first.
    /// Cancelled appointments are left out.
    /// </summary>
    public async Task<List<Appointment>> GetAgendasAsync(DateOnly date)
    {
        var day = date.ToDateTime(TimeOnly.MinValue);

        return await _context.Appointments
            .Include(a => a.TimeSlot).ThenInclude(t => t.Employee)
            .Include(a => a.Patient)
            .Include(a => a.Referral)
            .Where(a => a.TimeSlot.Date == day && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.TimeSlot.Employee.Name)
            .ThenBy(a => a.TimeSlot.StartTime)
            .ToListAsync();
    }

    /// <summary>
    /// The appointments of one patient that are not cancelled, earliest first, with the specialist and the care treatment.
    /// </summary>
    public async Task<List<Appointment>> GetByPatientBsnAsync(string bsn)
    {
        return await WithDetails()
            .Where(a => a.PatientBSN == bsn && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.TimeSlot.Date)
            .ThenBy(a => a.TimeSlot.StartTime)
            .ToListAsync();
    }

    /// <summary>
    /// One appointment with its time slot, specialist and care treatment, so it can be changed and saved.
    /// </summary>
    public async Task<Appointment?> GetByIdAsync(int appointmentId)
    {
        return await WithDetails().FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);
    }

    /// <summary>
    /// TOE-02: whether the patient has an appointment with this specialist. Past appointments count too, cancelled ones do not.
    /// </summary>
    public async Task<bool> HasAppointmentAsync(string patientBsn, string specialistUserId)
    {
        return await _context.Appointments.AnyAsync(a =>
            a.PatientBSN == patientBsn
            && a.TimeSlot.Employee.UserId == specialistUserId
            && a.Status != AppointmentStatus.Cancelled);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    private IQueryable<Appointment> WithDetails() =>
        _context.Appointments
            .Include(a => a.TimeSlot).ThenInclude(t => t.Employee)
            .Include(a => a.Referral).ThenInclude(r => r.CareTreatment);
}