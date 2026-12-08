namespace DeZachteHeelmeestersTests.MedicalRecord;

/// <summary>
/// An attachment in the timeline, as the API returns it: only the name and type, the file itself comes with its own request.
/// </summary>
public sealed record MedicalRecordAttachmentItem(int Id, string FileName, string ContentType);