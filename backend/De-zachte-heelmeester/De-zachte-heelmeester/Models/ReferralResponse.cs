namespace De_zachte_heelmeester.Models;

/// <summary>
/// A referral of the patient, so the patient can choose for which referral he makes an appointment.
/// The specialism and the duration come from the list of care treatments, so the patient sees what kind of appointment it is.
/// </summary>
public record ReferralResponse(int ReferralId, string CareCode, string Description, string Specialization, int DurationMinutes, string?Explanation , List<ReferralAttachmentResponse> Attachments);
