namespace DeZachteHeelmeestersTests.Access;

/// <summary>
/// One open request, as the patient gets it from the API.
/// </summary>
public sealed record ReceivedRequestItem(int Id, string RequestedByName, DateTime RequestedAt);

/// <summary>
/// The latest request of the specialist for one patient, as the specialist gets it from the API.
/// </summary>
public sealed record SentRequestItem(string PatientBsn, string Status, bool HasAccess);
