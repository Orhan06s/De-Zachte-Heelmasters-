using System.Globalization;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// Finds the free moments for a referral and books appointments without double bookings.
/// </summary>
public class AppointmentService : IAppointmentService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly ITimeSlotRepository _timeSlotRepository;
    private readonly IReferralRepository _referralRepository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly TimeProvider _clock;

    public AppointmentService(
        IEmployeeRepository employeeRepository,
        IPatientRepository patientRepository,
        ITimeSlotRepository timeSlotRepository,
        IReferralRepository referralRepository,
        IAppointmentRepository appointmentRepository,
        TimeProvider clock)
    {
        _employeeRepository = employeeRepository;
        _patientRepository = patientRepository;
        _timeSlotRepository = timeSlotRepository;
        _referralRepository = referralRepository;
        _appointmentRepository = appointmentRepository;
        _clock = clock;
    }

    /// <summary>
    /// Returns the referrals of the logged-in patient, newest first. Empty when the patient has no referral.
    /// </summary>
    public async Task<List<ReferralResponse>> GetReferralsAsync(string userId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return new List<ReferralResponse>();
        }

        var referrals = await _referralRepository.GetByPatientBsnAsync(patient.BSN);
        var appointments = await _referralRepository.GetActiveAppointmentsAsync(patient.BSN);
        return referrals
            .Select(r =>
            {
                var appointment = appointments.FirstOrDefault(a => a.ReferralId == r.ReferralId);
                return new ReferralResponse(
                    r.ReferralId,
                    r.CareCode,
                    r.CareTreatment.Description,
                    r.CareTreatment.Specialization,
                    r.CareTreatment.DurationQuarters * 15,
                    appointment != null,
                    appointment == null ? null : ToPlannedAppointment(appointment),
                    r.Explanation,
                    r.Attachments
                        .Select(a => new ReferralAttachmentResponse(a.ReferralAttachmentId, a.FileName, a.ContentType, a.Size))
                        .ToList());
            })
            .ToList();
    }

    /// <summary>
    /// Returns one attachment of a referral of the logged-in patient, with the file itself (VWZ-01 AC2).
    /// An attachment of another patient and an unknown attachment give the same NoAccess,
    /// so nobody can find out which attachments exist.
    /// </summary>
    public async Task<ReferralAttachmentResult> GetReferralAttachmentAsync(string userId, int attachmentId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return new ReferralAttachmentResult(AttachmentStatus.PatientNotFound, null);
        }

        var attachment = await _referralRepository.GetAttachmentAsync(attachmentId);
        if (attachment == null || attachment.Referral.PatientBSN != patient.BSN)
        {
            return new ReferralAttachmentResult(AttachmentStatus.NoAccess, null);
        }

        return new ReferralAttachmentResult(AttachmentStatus.Found, attachment);
    }

    // AFS-01 AC5: when and where the appointment of a referral is, so the patient sees it in the list.
    private static PlannedAppointmentResponse ToPlannedAppointment(Appointment appointment) =>
        new(DateOnly.FromDateTime(appointment.TimeSlot.Date),
            Format(appointment.TimeSlot.StartTime),
            Format(appointment.TimeSlot.EndTime),
            appointment.TimeSlot.Employee.Name);

    /// <summary>
    /// Returns the free moments for the referral of the logged-in patient, from the given date (today when empty)
    /// up to and including the end date. Without an end date seven days, at most six weeks.
    /// Only specialists with the specialism of the care code, only on the days they work,
    /// with the duration from the list of care treatments.
    /// AFS-04: with reschedule the current appointment of the referral does not block a moment and does not count as own appointment,
    /// so the patient can move it, also a little later.
    /// </summary>
    public async Task<ReferralSlotsResult> GetAvailableSlotsForReferralAsync(string userId, int referralId, DateOnly? from, DateOnly? to = null, bool reschedule = false)
    {
        var referral = await GetReferralOfPatientAsync(userId, referralId);
        if (referral == null)
        {
            return new ReferralSlotsResult(false, new List<ReferralSlotResponse>());
        }

        var movingTimeSlotId = reschedule ? await GetTimeSlotIdOfReferralAsync(referral) : null;
        return new ReferralSlotsResult(true, await GetSlotsAsync(referral, from, to, movingTimeSlotId));
    }

    /// <summary>
    /// AFS-05: the free moments to reschedule an appointment, for an employee. The same moments as the patient sees
    /// when he reschedules himself: all specialists who do the treatment, and the appointment itself does not block a moment.
    /// ReferralFound is false when there is no appointment with this id or it is cancelled.
    /// </summary>
    public async Task<ReferralSlotsResult> GetAvailableSlotsForAppointmentAsync(int appointmentId, DateOnly? from, DateOnly? to = null)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(appointmentId);
        var referral = appointment == null || appointment.Status == AppointmentStatus.Cancelled
            ? null
            : await _referralRepository.GetByIdAsync(appointment.ReferralId);
        if (appointment == null || referral == null)
        {
            return new ReferralSlotsResult(false, new List<ReferralSlotResponse>());
        }

        // The current moment with the same specialist is no new moment, so it is left out.
        // The same time with a colleague stays, that is how a colleague takes over the appointment.
        var current = appointment.TimeSlot;
        var currentDate = DateOnly.FromDateTime(current.Date);
        var currentStart = Format(current.StartTime);
        var slots = await GetSlotsAsync(referral, from, to, appointment.TimeSlotId);
        slots.RemoveAll(slot => slot.SpecialistId == current.EmployeeId && slot.Date == currentDate && slot.StartTime == currentStart);
        return new ReferralSlotsResult(true, slots);
    }

    // The free moments for a referral at every specialist who does the treatment. The time slot movingTimeSlotId
    // does not block a moment, for the appointment that is being rescheduled (AFS-04 and AFS-05).
    private async Task<List<ReferralSlotResponse>> GetSlotsAsync(Referral referral, DateOnly? from, DateOnly? to, int? movingTimeSlotId)
    {
        var treatment = referral.CareTreatment;
        var specialists = await _employeeRepository.GetBySpecializationAsync(treatment.Specialization);
        var slots = new List<ReferralSlotResponse>();
        var firstDay = from ?? DateOnly.FromDateTime(DutchNow());
        var lastDay = GetLastDay(firstDay, to);
        var ownAppointments = (await _timeSlotRepository.GetBookedByPatientAsync(referral.PatientBSN, firstDay, lastDay))
            .Where(t => t.TimeSlotId != movingTimeSlotId)
            .ToList();

        for (var date = firstDay; date <= lastDay; date = date.AddDays(1))
        {
            foreach (var specialist in specialists.Where(s => WorkingHours.IsWorkingDay(s.WorkDays, date)))
            {
                var freeTimes = await GetFreeTimesAsync(specialist.EmployeeId, date, treatment.DurationQuarters, movingTimeSlotId);
                slots.AddRange(freeTimes
                    .Where(t => !HasPassed(date, t.Start))
                    .Select(t => new ReferralSlotResponse(specialist.EmployeeId, specialist.Name, date, Format(t.Start), Format(t.End),
                        OverlapsOwnAppointment(ownAppointments, date, t.Start, t.End))));
            }
        }

        return slots.OrderBy(s => s.Date).ThenBy(s => s.StartTime).ThenBy(s => s.SpecialistName).ToList();
    }

    // Without an end date one week, like before. Six weeks is enough for one month in the calendar
    // and stops a request for a whole year, which would ask the database for every day.
    private static DateOnly GetLastDay(DateOnly firstDay, DateOnly? to)
    {
        const int DefaultDays = 7;
        const int MaxDays = 42;

        if (to == null)
        {
            return firstDay.AddDays(DefaultDays - 1);
        }

        var maxLastDay = firstDay.AddDays(MaxDays - 1);
        return to.Value < maxLastDay ? to.Value : maxLastDay;
    }

    /// <summary>
    /// Books an appointment for the referral of the logged-in patient. The duration comes from the care code of the referral.
    /// Returns ReferralNotFound when the patient has no referral with this id,
    /// ReferralAlreadyUsed when the referral already has an appointment that is not cancelled,
    /// SlotNotAvailable when the moment overlaps an appointment that is already booked,
    /// and PatientAlreadyBooked when the patient already has an appointment at that moment.
    /// </summary>
    public async Task<BookingResult> BookAsync(string userId, BookAppointmentRequest request)
    {
        var referral = await GetReferralOfPatientAsync(userId, request.ReferralId);
        if (referral == null)
        {
            return BookingResult.ReferralNotFound;
        }

        // AFS-01 AC5: one appointment per referral. A follow-up appointment is planned by the specialist.
        if (await _referralRepository.HasActiveAppointmentAsync(referral.ReferralId))
        {
            return BookingResult.ReferralAlreadyUsed;
        }

        var treatment = referral.CareTreatment;
        var specialists = await _employeeRepository.GetBySpecializationAsync(treatment.Specialization);
        var specialist = specialists.FirstOrDefault(s => s.EmployeeId == request.SpecialistId);
        if (specialist == null)
        {
            return BookingResult.SpecialistNotFound;
        }

        if (!TryGetTimes(request.StartTime, treatment.DurationQuarters, out var start, out var end) ||
            !WorkingHours.IsWorkingDay(specialist.WorkDays, request.Date) ||
            HasPassed(request.Date, start))
        {
            return BookingResult.InvalidRequest;
        }

        // The check and the save happen inside the lock, so two patients cannot both book the same moment.
        return await _timeSlotRepository.RunWithPlanningLockAsync(request.SpecialistId, async () =>
        {
            if (await _timeSlotRepository.IsTakenAsync(request.SpecialistId, request.Date, start, end))
            {
                return BookingResult.SlotNotAvailable;
            }

            // AFS-01 AC6: the patient cannot be at two places at the same time, also not with another referral.
            if (await _timeSlotRepository.PatientHasOverlapAsync(referral.PatientBSN, request.Date, start, end))
            {
                return BookingResult.PatientAlreadyBooked;
            }

            var timeSlot = new TimeSlot
            {
                EmployeeId = request.SpecialistId,
                Date = request.Date.ToDateTime(TimeOnly.MinValue),
                StartTime = start,
                EndTime = end
            };
            timeSlot.Appointments.Add(new Appointment { PatientBSN = referral.PatientBSN, ReferralId = referral.ReferralId });

            await _timeSlotRepository.AddAsync(timeSlot);
            return BookingResult.Booked;
        });
    }

    // AFS-04: the time slot of the appointment of this referral that is not cancelled, or null without an appointment.
    private async Task<int?> GetTimeSlotIdOfReferralAsync(Referral referral)
    {
        var appointments = await _referralRepository.GetActiveAppointmentsAsync(referral.PatientBSN);
        return appointments.FirstOrDefault(a => a.ReferralId == referral.ReferralId)?.TimeSlotId;
    }

    /// <summary>
    /// Returns every start time on the day where an appointment of the given length fits
    /// within the working hours without overlapping an appointment that is already booked.
    /// The time slot exceptTimeSlotId does not count, for the appointment that is being rescheduled (AFS-04).
    /// </summary>
    private async Task<List<(TimeSpan Start, TimeSpan End)>> GetFreeTimesAsync(int specialistId, DateOnly date, int durationQuarters, int? exceptTimeSlotId = null)
    {
        var freeTimes = new List<(TimeSpan Start, TimeSpan End)>();
        var duration = WorkingHours.Quarter * durationQuarters;
        var booked = (await _timeSlotRepository.GetBookedAsync(specialistId, date))
            .Where(b => b.TimeSlotId != exceptTimeSlotId)
            .ToList();

        for (var start = WorkingHours.Start; start + duration <= WorkingHours.End; start += WorkingHours.Quarter)
        {
            var end = start + duration;
            if (!booked.Any(b => Overlaps(start, end, b.StartTime, b.EndTime)))
            {
                freeTimes.Add((start, end));
            }
        }

        return freeTimes;
    }

    // A referral only counts when it belongs to the logged-in patient. A referral of someone else is treated as no referral.
    private async Task<Referral?> GetReferralOfPatientAsync(string userId, int referralId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return null;
        }

        var referral = await _referralRepository.GetByIdAsync(referralId);
        return referral != null && referral.PatientBSN == patient.BSN ? referral : null;
    }

    // Same overlap rule as TimeSlotRepository.IsTakenAsync(). Touching is not overlapping: 9:15-10:00 and 10:00-10:45 are both allowed.
    private static bool Overlaps(TimeSpan startA, TimeSpan endA, TimeSpan startB, TimeSpan endB) =>
        startA < endB && startB < endA;

    // AFS-01 AC6: true when the patient already has an appointment on this day that overlaps this moment.
    private static bool OverlapsOwnAppointment(List<TimeSlot> ownAppointments, DateOnly date, TimeSpan start, TimeSpan end) =>
        ownAppointments.Any(o => DateOnly.FromDateTime(o.Date) == date && Overlaps(start, end, o.StartTime, o.EndTime));

    private static bool TryGetTimes(string startTime, int durationQuarters, out TimeSpan start, out TimeSpan end)
    {
        end = TimeSpan.Zero;

        if (!TimeSpan.TryParseExact(startTime, @"hh\:mm", CultureInfo.InvariantCulture, out start) ||
            !IsValidDuration(durationQuarters))
        {
            return false;
        }

        end = start + WorkingHours.Quarter * durationQuarters;

        var startsOnQuarter = (start - WorkingHours.Start).Ticks % WorkingHours.Quarter.Ticks == 0;
        return startsOnQuarter && start >= WorkingHours.Start && end <= WorkingHours.End;
    }

    // True when the moment lies before the current time. A moment that has started is no longer free.
    private bool HasPassed(DateOnly date, TimeSpan start) =>
        date.ToDateTime(TimeOnly.FromTimeSpan(start)) < DutchNow();

    // The current time in the Netherlands, whatever time zone the server uses.
    private DateTime DutchNow() =>
        TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), WorkingHours.TimeZone).DateTime;

    private static bool IsValidDuration(int durationQuarters) =>
        durationQuarters >= 1 && durationQuarters <= WorkingHours.QuartersPerDay;

    private static string Format(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
}