namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// One appointment in the planning of the specialist, as the API returns it.
/// </summary>
public sealed record PlanningItem(string StartTime, string EndTime, string PatientName, string CareCode, string Description, string PatientBsn);
