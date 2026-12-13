namespace De_zachte_heelmeester.Services;

/// <summary>
/// The outcome of cancelling or rescheduling. The controller turns it into a status code and a message.
/// </summary>
public enum AppointmentChangeResult
{
    Done,
    NotFound,
    AlreadyStarted,
    InvalidRequest,
    SpecialistNotFound,
    SlotNotAvailable,
    PatientAlreadyBooked
}