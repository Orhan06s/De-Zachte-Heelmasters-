namespace De_zachte_heelmeester.Models;

/// <summary>
/// A referral of the patient, so the patient can choose for which referral he makes an appointment.
/// The specialism and the duration come from the list of care treatments, so the patient sees what kind of appointment it is.
/// HasAppointment is true when the referral already has an appointment that is not cancelled (AFS-01 AC5).
/// PlannedAppointment says when that appointment is, so the patient sees it in the list. Null without an appointment.
/// </summary>
public record ReferralResponse( int ReferralId, string CareCode, string Description, string Specialization, int DurationMinutes, bool HasAppointment, PlannedAppointmentResponse? PlannedAppointment, string? Explanation, List<ReferralAttachmentResponse> Attachments);