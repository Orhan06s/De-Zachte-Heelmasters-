namespace De_zachte_heelmeester.Models;

/// <summary>
/// AFS-05: one appointment in the agendas the employee sees. The times are written as "HH:mm".
/// The id of the appointment and the specialist are needed to reschedule it.
/// </summary>
public record AgendaItemResponse(
    int AppointmentId,
    int SpecialistId,
    string SpecialistName,
    string StartTime,
    string EndTime,
    string PatientName,
    string CareCode);
