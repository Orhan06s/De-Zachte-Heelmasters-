namespace De_zachte_heelmeester.Services;

/// <summary>
/// The outcome of asking access or answering a request. The controller turns it into a status code and a message.
/// </summary>
public enum AccessRequestResult
{
    Done,
    PatientNotFound,
    AlreadyHasAccess,
    AlreadyRequested,
    RequestNotFound,
    AlreadyAnswered
}
