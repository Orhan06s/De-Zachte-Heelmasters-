using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// One request of a specialist for access to the medical record of a patient (TOE-02).
/// The patient approves or denies it. An answered request is kept, so it stays clear who asked and what the answer was.
/// </summary>
public class AccessRequest
{
    [Key]
    public int AccessRequestId { get; set; }

    [Required]
    [StringLength(9)]
    public string PatientBSN { get; set; } = string.Empty;

    [Required]
    public string RequestedByUserId { get; set; } = string.Empty;

    public AccessRequestStatus Status { get; set; } = AccessRequestStatus.Pending;

    // Saved in UTC, the screen shows Dutch time
    public DateTime RequestedAt { get; set; }

    // Empty until the patient has answered
    public DateTime? AnsweredAt { get; set; }

    public Patient Patient { get; set; } = null!;
    public User RequestedBy { get; set; } = null!;
}
