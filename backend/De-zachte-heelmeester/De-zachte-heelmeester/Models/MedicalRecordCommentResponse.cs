namespace De_zachte_heelmeester.Models;

/// <summary>
/// A reaction on an event in the medical record, with who placed it and when (UTC).
/// Text is empty when the reaction only has an attachment.
/// </summary>
public record MedicalRecordCommentResponse(
    int Id,
    string AuthorName,
    string AuthorRole,
    DateTime CreatedAt,
    string? Text,
    List<MedicalRecordAttachmentResponse> Attachments);
