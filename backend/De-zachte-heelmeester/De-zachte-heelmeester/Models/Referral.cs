using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

/// <summary>
/// A referral from a general practitioner or a specialist. The care code says which treatment the patient needs,
/// the specialism and the duration come from the list of care treatments.
/// </summary>
public class Referral
{
    [Key]
    public int ReferralId { get; set; }

    [Required]
    [StringLength(9)]
    public string PatientBSN { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string CareCode { get; set; } = string.Empty;

    public Patient Patient { get; set; } = null!;

    public CareTreatment CareTreatment { get; set; } = null!;
    
    [StringLength(2000)]
    public string? Explanation { get; set; }
    
    [Required]
    public string CreatedByUserId { get; set; } = string.Empty;

    public User CreatedBy { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    
    public ICollection<ReferralAttachment> Attachments { get; set; }
        = new List<ReferralAttachment>();

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();
}
