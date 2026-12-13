namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// The appointment that is planned for a referral, as the API returns it (AFS-01 AC5).
/// </summary>
public sealed record PlannedAppointmentItem(DateOnly Date, string StartTime, string EndTime, string SpecialistName);
