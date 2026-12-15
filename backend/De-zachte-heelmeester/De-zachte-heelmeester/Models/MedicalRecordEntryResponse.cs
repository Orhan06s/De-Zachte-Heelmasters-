namespace De_zachte_heelmeester.Models;

/// <summary>
/// An event in the medical record, with who placed it and when (UTC), the attachments and the reactions (DOS-01 AC1).
/// The reactions are in order from old to new.
/// </summary>
public record MedicalRecordEntryResponse(
    int Id,
    string AuthorName,
    string AuthorRole,
    DateTime CreatedAt,
    string Text,
    List<MedicalRecordAttachmentResponse> Attachments,
    List<MedicalRecordCommentResponse> Comments);
