namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// A referral as the API returns it. HasAppointment is true when the referral already has an appointment (AFS-01 AC5).
/// </summary>
public sealed record ReferralItem(int ReferralId, string CareCode, string Description, bool HasAppointment = false);
