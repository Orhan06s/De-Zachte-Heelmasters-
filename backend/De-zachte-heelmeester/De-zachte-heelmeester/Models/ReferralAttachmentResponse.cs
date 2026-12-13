namespace De_zachte_heelmeester.Models;

/// <summary>
/// An attachment of a referral, without the file itself. The file can be downloaded separately with the id.
/// </summary>
public record ReferralAttachmentResponse(int ReferralAttachmentId, string FileName, string ContentType, long Size);