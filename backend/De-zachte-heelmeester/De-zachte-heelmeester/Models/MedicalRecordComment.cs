using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// A reaction on an event in the medical record. Placing a reaction comes with DOS-03, DOS-01 only shows it.
/// </summary>
public class MedicalRecordComment
{
    [Key]
    public int MedicalRecordCommentId { get; set; }
    public int MedicalRecordEntryId { get; set; }

    [Required]
    public string AuthorUserId { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string AuthorName { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string AuthorRole { get; set; } = string.Empty;

    // Saved in UTC, the screen shows Dutch time
    public DateTime CreatedAt { get; set; }

    // Empty when the reaction only has an attachment
    public string? Text { get; set; }

    public MedicalRecordEntry Entry { get; set; } = null!;
    public User Author { get; set; } = null!;
    public ICollection<MedicalRecordAttachment> Attachments { get; set; } = new List<MedicalRecordAttachment>();
}
