using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class TimeSlotRepository : ITimeSlotRepository
{
    private readonly ApplicationDbContext _context;

    public TimeSlotRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<TimeSlot>> GetBookedAsync(int specialistId, DateOnly date)
    {
        return await BookedTimeSlots(specialistId, date).ToListAsync();
    }

    public async Task<bool> IsTakenAsync(int specialistId, DateOnly date, TimeSpan start, TimeSpan end, int? exceptTimeSlotId = null)
    {
        // Same overlap rule as AppointmentService.Overlaps(), written out here so the database can run it.
        // exceptTimeSlotId: the own old moment of an appointment that is rescheduled does not count as taken.
        return await BookedTimeSlots(specialistId, date)
            .Where(t => exceptTimeSlotId == null || t.TimeSlotId != exceptTimeSlotId)
            .AnyAsync(t => t.StartTime < end && start < t.EndTime);
    }

    public async Task AddAsync(TimeSlot timeSlot)
    {
        _context.TimeSlots.Add(timeSlot);
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Runs the work inside a transaction that holds a lock on the planning of one specialist.
    /// Two patients can confirm the same moment at the same time. Without this lock both would
    /// see the moment as free and both would save it. The lock lets only one booking at a time
    /// check and save the planning of this specialist, the other one waits until the transaction ends.
    /// </summary>
    public async Task<T> RunWithPlanningLockAsync<T>(int specialistId, Func<Task<T>> work)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var resource = $"planning-specialist-{specialistId}";
        await _context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 50000, 'Could not lock the planning of the specialist.', 1;
            """);

        var result = await work();

        // Ending the transaction also releases the lock.
        await transaction.CommitAsync();
        return result;
    }

    private IQueryable<TimeSlot> BookedTimeSlots(int specialistId, DateOnly date)
    {
        var day = date.ToDateTime(TimeOnly.MinValue);

        return _context.TimeSlots.Where(t =>
            t.EmployeeId == specialistId &&
            t.Date == day &&
            t.Appointments.Any(a => a.Status != AppointmentStatus.Cancelled));
    }

    /// <summary>
    /// AFS-01 AC6: true when the patient already has an appointment that is not cancelled and overlaps this moment,
    /// at any specialist. Same overlap rule as IsTakenAsync(): touching is not overlapping.
    /// </summary>
    public async Task<bool> PatientHasOverlapAsync(string patientBsn, DateOnly date, TimeSpan start, TimeSpan end, int? exceptTimeSlotId = null)
    {
        var day = date.ToDateTime(TimeOnly.MinValue);

        // AFS-04: when rescheduling, the appointment that moves does not count
        return await _context.Appointments.AnyAsync(a =>
            a.PatientBSN == patientBsn &&
            a.Status != AppointmentStatus.Cancelled &&
            (exceptTimeSlotId == null || a.TimeSlotId != exceptTimeSlotId) &&
            a.TimeSlot.Date == day &&
            a.TimeSlot.StartTime < end && start < a.TimeSlot.EndTime);
    }

    /// <summary>
    /// AFS-01 AC6: the moments in this period where the patient already has an appointment that is not cancelled,
    /// at any specialist. Used to mark the free moments that overlap with them.
    /// </summary>
    public async Task<List<TimeSlot>> GetBookedByPatientAsync(string patientBsn, DateOnly firstDay, DateOnly lastDay)
    {
        var from = firstDay.ToDateTime(TimeOnly.MinValue);
        var to = lastDay.ToDateTime(TimeOnly.MinValue);

        return await _context.TimeSlots
            .Where(t => t.Date >= from && t.Date <= to &&
                t.Appointments.Any(a => a.PatientBSN == patientBsn && a.Status != AppointmentStatus.Cancelled))
            .ToListAsync();
    }
}