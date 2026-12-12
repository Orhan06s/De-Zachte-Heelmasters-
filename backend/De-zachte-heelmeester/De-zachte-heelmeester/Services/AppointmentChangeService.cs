using System.Globalization;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// AFS-04: a patient sees his appointments and can cancel or reschedule them, as long as they have not started.
/// </summary>
public class AppointmentChangeService : IAppointmentChangeService
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ITimeSlotRepository _timeSlotRepository;
    private readonly TimeProvider _clock;

    public AppointmentChangeService(
        IAppointmentRepository appointmentRepository,
        IPatientRepository patientRepository,
        IEmployeeRepository employeeRepository,
        ITimeSlotRepository timeSlotRepository,
        TimeProvider clock)
    {
        _appointmentRepository = appointmentRepository;
        _patientRepository = patientRepository;
        _employeeRepository = employeeRepository;
        _timeSlotRepository = timeSlotRepository;
        _clock = clock;
    }

    /// <summary>
    /// Returns the appointments of the logged-in patient that are not cancelled, earliest first.
    /// </summary>
    public async Task<List<MyAppointmentResponse>> GetMyAppointmentsAsync(string userId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return new List<MyAppointmentResponse>();
        }

        var appointments = await _appointmentRepository.GetByPatientBsnAsync(patient.BSN);
        return appointments
            .Select(a => new MyAppointmentResponse(
                a.AppointmentId,
                a.ReferralId,
                a.Referral.CareTreatment.Description,
                a.TimeSlot.EmployeeId,
                a.TimeSlot.Employee.Name,
                DateOnly.FromDateTime(a.TimeSlot.Date),
                Format(a.TimeSlot.StartTime),
                Format(a.TimeSlot.EndTime),
                !HasStarted(a.TimeSlot)))
            .ToList();
    }

    /// <summary>
    /// AC1: cancels the appointment. The status becomes Cancelled, so the moment is free again and the history stays.
    /// AC3: an appointment that has started or is over stays as it is.
    /// </summary>
    public async Task<AppointmentChangeResult> CancelAsync(string userId, int appointmentId)
    {
        var appointment = await GetAppointmentOfPatientAsync(userId, appointmentId);
        if (appointment == null)
        {
            return AppointmentChangeResult.NotFound;
        }

        if (HasStarted(appointment.TimeSlot))
        {
            return AppointmentChangeResult.AlreadyStarted;
        }

        appointment.Status = AppointmentStatus.Cancelled;
        await _appointmentRepository.SaveChangesAsync();
        return AppointmentChangeResult.Done;
    }

    /// <summary>
    /// AC2: moves the appointment to a new free moment. The old moment is free again.
    /// AC3: an appointment that has started or is over stays as it is.
    /// </summary>
    public async Task<AppointmentChangeResult> RescheduleAsync(string userId, int appointmentId, RescheduleAppointmentRequest request)
    {
        var appointment = await GetAppointmentOfPatientAsync(userId, appointmentId);
        return await MoveAsync(appointment, request);
    }

    /// <summary>
    /// AFS-05: an employee moves the appointment of any patient, for example when the specialist is absent.
    /// The new moment may be with another specialist who does the same treatment. The rules are the same as for the patient.
    /// </summary>
    public async Task<AppointmentChangeResult> RescheduleByEmployeeAsync(int appointmentId, RescheduleAppointmentRequest request)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(appointmentId);
        if (appointment?.Status == AppointmentStatus.Cancelled)
        {
            appointment = null;
        }

        return await MoveAsync(appointment, request);
    }

    // Moves the appointment to the new moment, when it has not started and the new moment is free.
    private async Task<AppointmentChangeResult> MoveAsync(Appointment? appointment, RescheduleAppointmentRequest request)
    {
        if (appointment == null)
        {
            return AppointmentChangeResult.NotFound;
        }

        if (HasStarted(appointment.TimeSlot))
        {
            return AppointmentChangeResult.AlreadyStarted;
        }

        var treatment = appointment.Referral.CareTreatment;
        var specialists = await _employeeRepository.GetBySpecializationAsync(treatment.Specialization);
        var specialist = specialists.FirstOrDefault(s => s.EmployeeId == request.SpecialistId);
        if (specialist == null)
        {
            return AppointmentChangeResult.SpecialistNotFound;
        }

        if (!WorkingHours.TryGetTimes(request.StartTime, treatment.DurationQuarters, out var start, out var end) ||
            !WorkingHours.IsWorkingDay(specialist.WorkDays, request.Date) ||
            request.Date.ToDateTime(TimeOnly.FromTimeSpan(start)) < DutchNow())
        {
            return AppointmentChangeResult.InvalidRequest;
        }

        // Same lock as booking, so nobody else can book the new moment at the same time.
        // The own old moment does not count as taken, so the patient can move a little later.
        return await _timeSlotRepository.RunWithPlanningLockAsync(request.SpecialistId, async () =>
        {
            if (await _timeSlotRepository.IsTakenAsync(request.SpecialistId, request.Date, start, end, appointment.TimeSlotId))
            {
                return AppointmentChangeResult.SlotNotAvailable;
            }

            // Like booking (AFS-01 AC6): the patient cannot be at two places at the same time.
            // The appointment that moves does not count.
            if (await _timeSlotRepository.PatientHasOverlapAsync(appointment.PatientBSN, request.Date, start, end, appointment.TimeSlotId))
            {
                return AppointmentChangeResult.PatientAlreadyBooked;
            }

            var timeSlot = appointment.TimeSlot;
            timeSlot.EmployeeId = request.SpecialistId;
            timeSlot.Date = request.Date.ToDateTime(TimeOnly.MinValue);
            timeSlot.StartTime = start;
            timeSlot.EndTime = end;

            await _appointmentRepository.SaveChangesAsync();
            return AppointmentChangeResult.Done;
        });
    }

    // An appointment only counts when it belongs to the logged-in patient and is not cancelled.
    private async Task<Appointment?> GetAppointmentOfPatientAsync(string userId, int appointmentId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return null;
        }

        var appointment = await _appointmentRepository.GetByIdAsync(appointmentId);
        return appointment != null &&
               appointment.PatientBSN == patient.BSN &&
               appointment.Status != AppointmentStatus.Cancelled
            ? appointment
            : null;
    }

    // True when the appointment has started or is over, on Dutch time.
    private bool HasStarted(TimeSlot timeSlot) =>
        timeSlot.Date.Add(timeSlot.StartTime) <= DutchNow();

    private DateTime DutchNow() =>
        TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), WorkingHours.TimeZone).DateTime;

    private static string Format(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
}