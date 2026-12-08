namespace De_zachte_heelmeester.Models;

/// <summary>
/// The appointment that is planned for a referral: on which day, at what time and at which specialist (AFS-01 AC5).
/// The times are written as "HH:mm".
/// </summary>
public record PlannedAppointmentResponse(DateOnly Date, string StartTime, string EndTime, string SpecialistName);
