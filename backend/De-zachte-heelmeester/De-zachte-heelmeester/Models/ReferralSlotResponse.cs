namespace De_zachte_heelmeester.Models;

/// <summary>
/// A free moment for a referral: which specialist, on which day and at what time. The times are written as "HH:mm".
/// OverlapsOwnAppointment is true when the patient already has an appointment at that moment, at any specialist (AFS-01 AC6).
/// The moment stays in the list, so the patient sees why he cannot choose it.
/// </summary>
public record ReferralSlotResponse(int SpecialistId, string SpecialistName, DateOnly Date, string StartTime, string EndTime, bool OverlapsOwnAppointment);
