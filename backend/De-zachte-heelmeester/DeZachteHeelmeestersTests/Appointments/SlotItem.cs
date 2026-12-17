namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// A free moment as the API returns it. OverlapsOwnAppointment is true when the patient already has
/// an appointment at that moment, at any specialist (AFS-01 AC6).
/// </summary>
public sealed record SlotItem(int SpecialistId, string SpecialistName, DateOnly Date, string StartTime, string EndTime, bool OverlapsOwnAppointment = false);
