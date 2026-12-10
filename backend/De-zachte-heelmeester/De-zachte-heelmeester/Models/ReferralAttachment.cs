using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// A file (photo or PDF) that the general practitioner added to a referral.
/// </summary>
public class ReferralAttachment
{
    [Key]
    public int ReferralAttachmentId { get; set; }

    public int ReferralId { get; set; }

    [Required]
    [StringLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long Size { get; set; }

    [Required]
    public byte[] Data { get; set; } = [];

    public Referral Referral { get; set; } = null!;
}