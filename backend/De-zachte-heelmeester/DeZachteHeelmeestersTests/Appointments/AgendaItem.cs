namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// One appointment in the agendas the employee sees, as the API returns it.
/// </summary>
public sealed record AgendaItem(int AppointmentId, int SpecialistId, string SpecialistName, string StartTime, string EndTime, string PatientName, string CareCode);
