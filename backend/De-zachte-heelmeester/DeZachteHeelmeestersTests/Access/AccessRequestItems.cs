namespace DeZachteHeelmeestersTests.Access;

/// <summary>
/// One open request, as the patient gets it from the API.
/// </summary>
public sealed record ReceivedRequestItem(int Id, string RequestedByName, DateTime RequestedAt);

/// <summary>
/// What the specialist sees for one patient, as he gets it from the API.
/// Status is null when the patient gave access without a request.
/// </summary>
public sealed record SentRequestItem(string PatientBsn, string? Status, bool HasAccess);
