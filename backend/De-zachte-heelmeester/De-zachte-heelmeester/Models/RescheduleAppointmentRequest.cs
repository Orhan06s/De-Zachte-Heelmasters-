namespace De_zachte_heelmeester.Models;

/// <summary>
/// The new moment for an appointment the patient wants to reschedule.
/// </summary>
public class RescheduleAppointmentRequest
{
    public int SpecialistId { get; set; }

    public DateOnly Date { get; set; }

    public string StartTime { get; set; } = string.Empty;
}