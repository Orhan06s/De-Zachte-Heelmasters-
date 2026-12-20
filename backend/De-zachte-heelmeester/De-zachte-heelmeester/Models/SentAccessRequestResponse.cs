namespace De_zachte_heelmeester.Models;

/// <summary>
/// The latest request of a specialist for one patient. HasAccess is separate from Status,
/// because a patient can withdraw the access after he approved the request (TOE-01 AC2).
/// Status is null when the patient gave access himself, without a request.
/// </summary>
public record SentAccessRequestResponse(string PatientBsn, string? Status, bool HasAccess);
