using System.Net;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// AFS-03 Specialist sees his planning.
/// Integration tests for test cases TC-AFS-09 to TC-AFS-12 from the test plan (TC-AFS-09 = AC1, TC-AFS-10 = AC2, TC-AFS-11 = AC3, TC-AFS-12 = only the role specialist has access).
/// </summary>
[TestClass]
public class SpecialistPlanningIntegrationTest
{
    [TestMethod]
    [TestProperty("AFS-03", "AC1")]
    public async Task TC_AFS_09_OpenPlanning_ShowAppointmentWithPatientCareCode()
    {
        // Arrange: a patient books an appointment at 10:00 with the specialist
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync("Cardiologie");
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var referralId = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");

        var booking = await AppointmentTestHelpers.BookAsync(patient, referralId, specialist.EmployeeId, date, "10:00");
        Assert.AreEqual(HttpStatusCode.Created, booking.StatusCode, "Booking should succeed first.");

        // Act
        var planning = await AppointmentTestHelpers.GetPlanningAsync(specialist, date);

        // Assert: the appointment with time, patient and care code.
        Assert.HasCount(1, planning);
        Assert.AreEqual("10:00", planning[0].StartTime);
        Assert.AreEqual("10:45", planning[0].EndTime);
        Assert.AreEqual("Test Patient", planning[0].PatientName);
        Assert.AreEqual("Z0001", planning[0].CareCode);
        Assert.AreEqual("Consult hart", planning[0].Description);
    }
}
