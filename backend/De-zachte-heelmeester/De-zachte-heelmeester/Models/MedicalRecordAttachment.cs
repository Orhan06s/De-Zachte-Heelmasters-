using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// A photo or pdf with an event or a reaction. Saved in the database, so the backup also has the attachments.
/// Belongs to exactly one event or one reaction.
/// </summary>
public class MedicalRecordAttachment
{
    [Key]
    public int MedicalRecordAttachmentId { get; set; }
    public int? MedicalRecordEntryId { get; set; }
    public int? MedicalRecordCommentId { get; set; }

    [Required]
    [StringLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    [Required]
    public byte[] Data { get; set; } = [];

    public MedicalRecordEntry? Entry { get; set; }
    public MedicalRecordComment? Comment { get; set; }
}
