namespace De_zachte_heelmeester.Models;

/// <summary>
/// One appointment in the planning of a specialist for one day. The times are written as "HH:mm".
/// The care code and description come from the referral, so the specialist knows what the appointment is for.
/// </summary>
public record PlanningItemResponse(string StartTime, string EndTime, string PatientName, string CareCode, string Description);
