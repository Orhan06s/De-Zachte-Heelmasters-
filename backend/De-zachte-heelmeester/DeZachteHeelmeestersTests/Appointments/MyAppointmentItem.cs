namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// An appointment of the patient as the API returns it.
/// </summary>
public sealed record MyAppointmentItem(
    int AppointmentId,
    int ReferralId,
    string Description,
    int SpecialistId,
    string SpecialistName,
    DateOnly Date,
    string StartTime,
    string EndTime,
    bool CanChange);