namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// A referral as the API returns it. HasAppointment is true when the referral already has an appointment (AFS-01 AC5).
/// PlannedAppointment says when that appointment is, so the patient sees it in the list.
/// Explanation and Attachments come from the huisarts (VWZ-01 AC2).
/// </summary>
public sealed record ReferralItem(
    int ReferralId,
    string CareCode,
    string Description,
    bool HasAppointment = false,
    PlannedAppointmentItem? PlannedAppointment = null,
    string? Explanation = null,
    List<ReferralAttachmentItem>? Attachments = null);
