using System.Net;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// AFS-01 AC5: a patient makes one appointment per referral.
/// A follow-up appointment is planned by the specialist (AFS-10), a new treatment needs a new referral (VWZ-03).
/// Integration tests for test cases TC-AFS-14 and TC-AFS-17.
/// Z0001 "Consult hart" is Cardiologie and takes 3 quarters of an hour.
/// </summary>
[TestClass]
public class OneAppointmentPerReferralIntegrationTest
{
    // Text shown to the patient, so it stays in Dutch.
    private const string ReferralAlreadyUsedMessage = "Voor deze doorverwijzing heb je al een afspraak.";

    [TestMethod]
    [TestProperty("AFS-01", "AC5")]
    public async Task TC_AFS_14_ReferralWithAppointment_SecondBookingIsRefused()
    {
        // Arrange: two cardiologists, the patient already booked his referral at the first one
        var cardiologist1 = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        var cardiologist2 = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var referralId = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");

        var first = await AppointmentTestHelpers.BookAsync(patient, referralId, cardiologist1, date, "10:00");
        Assert.AreEqual(HttpStatusCode.Created, first.StatusCode, "The first booking should succeed.");

        // Act: the same moment at the other cardiologist, and another moment at the same cardiologist
        var sameTimeOtherSpecialist = await AppointmentTestHelpers.BookAsync(patient, referralId, cardiologist2, date, "10:00");
        var otherTimeSameSpecialist = await AppointmentTestHelpers.BookAsync(patient, referralId, cardiologist1, date, "13:00");

        // Assert: both are refused with the message and only the first appointment is saved
        Assert.AreEqual(HttpStatusCode.Conflict, sameTimeOtherSpecialist.StatusCode, "Same referral at the other cardiologist should be refused (409).");
        Assert.AreEqual(ReferralAlreadyUsedMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(sameTimeOtherSpecialist));

        Assert.AreEqual(HttpStatusCode.Conflict, otherTimeSameSpecialist.StatusCode, "Same referral at another time should be refused (409).");
        Assert.AreEqual(ReferralAlreadyUsedMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(otherTimeSameSpecialist));

        Assert.AreEqual(1, await AppointmentTestHelpers.CountAppointmentsAsync(cardiologist1, date), "Only the first appointment should be saved.");
        Assert.AreEqual(0, await AppointmentTestHelpers.CountAppointmentsAsync(cardiologist2, date), "Nothing should be saved at the other cardiologist.");
    }

    [TestMethod]
    [TestProperty("AFS-01", "AC5")]
    public async Task TC_AFS_17_ReferralWithAppointment_IsMarkedInList()
    {
        // Arrange: the patient has two referrals and books only the first one
        var cardiologist = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var bookedReferral = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");
        var freeReferral = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");

        var slots = await AppointmentTestHelpers.GetAvailableSlotsAsync(patient, bookedReferral, date);
        var specialistName = slots.First(s => s.SpecialistId == cardiologist).SpecialistName;

        var booking = await AppointmentTestHelpers.BookAsync(patient, bookedReferral, cardiologist, date, "10:00");
        Assert.AreEqual(HttpStatusCode.Created, booking.StatusCode, "The booking should succeed.");

        // Act
        var referrals = await AppointmentTestHelpers.GetReferralsAsync(patient);
        var booked = referrals.Single(r => r.ReferralId == bookedReferral);
        var free = referrals.Single(r => r.ReferralId == freeReferral);

        // Assert: only the booked referral says it already has an appointment
        Assert.IsTrue(booked.HasAppointment, "The booked referral should say it already has an appointment.");
        Assert.IsFalse(free.HasAppointment, "The other referral has no appointment yet.");

        // The patient also sees when the appointment is and at which specialist
        Assert.AreEqual(new PlannedAppointmentItem(date, "10:00", "10:45", specialistName), booked.PlannedAppointment,
            "The booked referral should show the day, the time and the specialist of the appointment.");
        Assert.IsNull(free.PlannedAppointment, "The other referral has no planned appointment.");
    }
}
