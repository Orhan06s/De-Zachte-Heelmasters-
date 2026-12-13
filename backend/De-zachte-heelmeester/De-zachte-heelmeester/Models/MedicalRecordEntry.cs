using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// One event in the medical record of a patient, shown in the timeline (DOS-01).
/// Events are only added, never changed or deleted. Name and role of the author are saved
/// at the moment of placing, so the timeline stays the same when a name or role changes later.
/// </summary>
public class MedicalRecordEntry
{
    [Key]
    public int MedicalRecordEntryId { get; set; }

    [Required]
    [StringLength(9)]
    public string PatientBSN { get; set; } = string.Empty;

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

    [Required]
    public string Text { get; set; } = string.Empty;

    public Patient Patient { get; set; } = null!;
    public User Author { get; set; } = null!;
    public ICollection<MedicalRecordComment> Comments { get; set; } = new List<MedicalRecordComment>();
    public ICollection<MedicalRecordAttachment> Attachments { get; set; } = new List<MedicalRecordAttachment>();
}
