using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// A file (such as a photo or PDF) attached to a dossier event.
/// </summary>
public class DossierAttachment
{
    [Key]
    public int AttachmentId { get; set; }

    [Required]
    public int EventId { get; set; }

    [Required]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public string ContentType { get; set; } = string.Empty;

    [Required]
    public byte[] Data { get; set; } = Array.Empty<byte>();

    public DossierEvent DossierEvent { get; set; } = null!;
}