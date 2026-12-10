namespace DeZachteHeelmeestersTests.MedicalRecord;

/// <summary>
/// One reaction on an event, as the API returns it.
/// </summary>
public sealed record MedicalRecordCommentItem(
    int Id,
    string AuthorName,
    string AuthorRole,
    DateTime CreatedAt,
    string? Text,
    List<MedicalRecordAttachmentItem> Attachments);
