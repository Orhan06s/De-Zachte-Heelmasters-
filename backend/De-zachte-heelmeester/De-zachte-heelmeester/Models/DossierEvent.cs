using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// One event on the timeline of a patient's medical dossier, such as a consultation note or test result.
/// </summary>
public class DossierEvent
{
    [Key]
    public int EventId { get; set; }

    [Required]
    [StringLength(9)]
    public string PatientBSN { get; set; } = string.Empty;

    [Required]
    public string AuthorName { get; set; } = string.Empty;

    [Required]
    public string AuthorRole { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    public DateTime CreatedAt { get; set; }

    public Patient Patient { get; set; } = null!;

    public ICollection<DossierAttachment> Attachments { get; set; } = new List<DossierAttachment>();

    public ICollection<DossierComment> Comments { get; set; } = new List<DossierComment>();
}