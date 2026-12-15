namespace De_zachte_heelmeester.Models;

/// <summary>
/// An attachment in the timeline of the medical record: only the name and the type.
/// The file itself comes with its own request, so the timeline stays small.
/// </summary>
public record MedicalRecordAttachmentResponse(int Id, string FileName, string ContentType);
