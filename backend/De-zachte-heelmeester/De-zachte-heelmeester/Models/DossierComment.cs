using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// A comment on a dossier event, placed by a healthcare provider or the patient.
/// </summary>
public class DossierComment
{
    [Key]
    public int CommentId { get; set; }

    [Required]
    public int EventId { get; set; }

    [Required]
    public string AuthorName { get; set; } = string.Empty;

    [Required]
    public string AuthorRole { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    public DateTime CreatedAt { get; set; }

    public DossierEvent DossierEvent { get; set; } = null!;
}