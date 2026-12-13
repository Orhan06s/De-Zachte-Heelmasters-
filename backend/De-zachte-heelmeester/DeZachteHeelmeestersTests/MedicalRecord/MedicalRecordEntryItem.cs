namespace DeZachteHeelmeestersTests.MedicalRecord;

/// <summary>
/// One event in the medical record, as the API returns it.
/// </summary>
public sealed record MedicalRecordEntryItem(
    int Id,
    string AuthorName,
    string AuthorRole,
    DateTime CreatedAt,
    string Text,
    List<MedicalRecordAttachmentItem> Attachments,
    List<MedicalRecordCommentItem> Comments);