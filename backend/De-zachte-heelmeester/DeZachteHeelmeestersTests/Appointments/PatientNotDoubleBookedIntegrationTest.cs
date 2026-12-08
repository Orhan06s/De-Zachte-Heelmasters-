using System.Net;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// AFS-01 AC6: a patient is never at two places at the same time, also not with two different referrals.
/// Integration test for test case TC-AFS-16.
/// Z0001 "Consult hart" is Cardiologie and takes 3 quarters, Z0003 "Consult longen" is Longgeneeskunde and takes 2 quarters.
/// </summary>
[TestClass]
public class PatientNotDoubleBookedIntegrationTest
{
    // Text shown to the patient, so it stays in Dutch.
    private const string PatientAlreadyBookedMessage = "Je hebt op dit moment al een afspraak.";

    [TestMethod]
    [TestProperty("AFS-01", "AC6")]
    public async Task TC_AFS_16_OverlapWithOwnAppointment_BookingIsRefused()
    {
        // Arrange: the patient has a heart consult from 10:00 to 10:45 and two referrals for the lungs
        var cardiologist = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        var pulmonologist = await AppointmentTestHelpers.CreateSpecialistAsync("Longgeneeskunde");
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var heartReferral = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");
        var lungReferral1 = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0003");
        var lungReferral2 = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0003");

        var heart = await AppointmentTestHelpers.BookAsync(patient, heartReferral, cardiologist, date, "10:00");
        Assert.AreEqual(HttpStatusCode.Created, heart.StatusCode, "The heart consult from 10:00 to 10:45 should succeed.");

        // Act: 9:45-10:15 ends inside, 10:30-11:00 starts inside the heart consult
        var endsInside = await AppointmentTestHelpers.BookAsync(patient, lungReferral1, pulmonologist, date, "09:45");
        var startsInside = await AppointmentTestHelpers.BookAsync(patient, lungReferral1, pulmonologist, date, "10:30");

        // Boundary values: these touch the heart consult but do not overlap
        var touchingBefore = await AppointmentTestHelpers.BookAsync(patient, lungReferral1, pulmonologist, date, "09:30");
        var touchingAfter = await AppointmentTestHelpers.BookAsync(patient, lungReferral2, pulmonologist, date, "10:45");

        // Assert
        Assert.AreEqual(HttpStatusCode.Conflict, endsInside.StatusCode, "9:45-10:15 overlaps with 10:00-10:45 and should be refused (409).");
        Assert.AreEqual(PatientAlreadyBookedMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(endsInside));

        Assert.AreEqual(HttpStatusCode.Conflict, startsInside.StatusCode, "10:30-11:00 overlaps with 10:00-10:45 and should be refused (409).");
        Assert.AreEqual(PatientAlreadyBookedMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(startsInside));

        Assert.AreEqual(HttpStatusCode.Created, touchingBefore.StatusCode, "9:30-10:00 does not overlap and should succeed.");
        Assert.AreEqual(HttpStatusCode.Created, touchingAfter.StatusCode, "10:45-11:15 does not overlap and should succeed.");

        Assert.AreEqual(2, await AppointmentTestHelpers.CountAppointmentsAsync(pulmonologist, date), "Only the two touching appointments should be saved.");
    }
}
