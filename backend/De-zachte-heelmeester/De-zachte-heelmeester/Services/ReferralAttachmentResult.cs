using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// The result of opening an attachment of a referral (VWZ-01 AC2). Attachment is only filled when Status is Found.
/// Uses the same AttachmentStatus as the medical record.
/// </summary>
public record ReferralAttachmentResult(AttachmentStatus Status, ReferralAttachment? Attachment);
