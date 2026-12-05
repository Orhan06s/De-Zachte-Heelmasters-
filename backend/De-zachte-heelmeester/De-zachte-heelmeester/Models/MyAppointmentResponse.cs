namespace De_zachte_heelmeester.Models;

/// <summary>
/// An appointment of the patient. CanChange is false when the appointment has started or is over,
/// so the screen can turn off the buttons to cancel or reschedule.
/// </summary>
public record MyAppointmentResponse(
    int AppointmentId,
    int ReferralId,
    string Description,
    int SpecialistId,
    string SpecialistName,
    DateOnly Date,
    string StartTime,
    string EndTime,
    bool CanChange);