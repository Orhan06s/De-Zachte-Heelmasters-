namespace De_zachte_heelmeester.Models;

/// <summary>
/// One open request, as the patient sees it.
/// </summary>
public record ReceivedAccessRequestResponse(int Id, string RequestedByName, DateTime RequestedAt);
