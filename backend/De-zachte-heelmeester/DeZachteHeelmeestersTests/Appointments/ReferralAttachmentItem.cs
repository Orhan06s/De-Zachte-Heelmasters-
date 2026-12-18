namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// An attachment of a referral as the API returns it, without the file itself (VWZ-01 AC2).
/// </summary>
public sealed record ReferralAttachmentItem(int ReferralAttachmentId, string FileName, string ContentType, long Size);
