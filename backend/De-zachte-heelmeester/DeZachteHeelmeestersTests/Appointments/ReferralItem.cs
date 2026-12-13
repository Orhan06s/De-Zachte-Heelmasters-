namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// A referral as the API returns it. HasAppointment is true when the referral already has an appointment (AFS-01 AC5).
/// PlannedAppointment says when that appointment is, so the patient sees it in the list.
/// </summary>
public sealed record ReferralItem(int ReferralId, string CareCode, string Description, bool HasAppointment = false, PlannedAppointmentItem? PlannedAppointment = null);
