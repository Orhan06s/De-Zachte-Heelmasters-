using System.Net;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// AFS-03 Specialist sees his planning.
/// Integration tests for test cases TC-AFS-09 to TC-AFS-13 from the test plan (TC-AFS-09 = AC1, TC-AFS-10 = AC2, TC-AFS-11 = AC3, TC-AFS-12 = only the role specialist has access, TC-AFS-13 = a specialist without employee details gets a message).
/// </summary>
[TestClass]
public class SpecialistPlanningIntegrationTest
{
    private const string NoEmployeeMessage = "Bij dit account zijn geen gegevens van een specialist gevonden.";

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
        Assert.AreEqual(patient.Bsn, planning[0].PatientBsn);
        Assert.AreEqual("Z0001", planning[0].CareCode);
        Assert.AreEqual("Consult hart", planning[0].Description);
    }

    [TestMethod]
    [TestProperty("AFS-03", "AC2")]
    public async Task TC_AFS_10_AppointmentOfOtherSpecialist_IsNotInPlanning()
    {
        // Arrange: one appointment with this specialist at 10:00, one with another cardiologist at 11:00 on the same day
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync("Cardiologie");
        var otherSpecialistId = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        var date = AppointmentTestHelpers.MondayInFourWeeks();

        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var referralId = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");
        using var otherPatient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var otherReferralId = await AppointmentTestHelpers.CreateReferralAsync(otherPatient, "Z0001");

        var booking = await AppointmentTestHelpers.BookAsync(patient, referralId, specialist.EmployeeId, date, "10:00");
        var otherBooking = await AppointmentTestHelpers.BookAsync(otherPatient, otherReferralId, otherSpecialistId, date, "11:00");
        Assert.AreEqual(HttpStatusCode.Created, booking.StatusCode, "Booking should succeed first.");
        Assert.AreEqual(HttpStatusCode.Created, otherBooking.StatusCode, "Booking should succeed first.");

        // Act
        var planning = await AppointmentTestHelpers.GetPlanningAsync(specialist, date);

        // Assert: only the appointment of this specialist, made in this application
        Assert.HasCount(1, planning);
        Assert.AreEqual("10:00", planning[0].StartTime);
    }

    [TestMethod]
    [TestProperty("AFS-03", "AC3")]
    public async Task TC_AFS_11_DayWithoutAppointments_GivesEmptyPlanning()
    {
        // Arrange: a specialist without appointments
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync("Cardiologie");
        var date = AppointmentTestHelpers.MondayInFourWeeks();

        // Act
        var planning = await AppointmentTestHelpers.GetPlanningAsync(specialist, date);

        // Assert: an empty list, not an error. The screen shows that there are no appointments.
        Assert.IsEmpty(planning);
    }

    [TestMethod]
    [TestProperty("AFS-03", "DoD")]
    [DataRow("Patient")]
    [DataRow("Huisarts")]
    [DataRow("Medewerker")]
    [DataRow("Beheerder")]
    public async Task TC_AFS_12_OtherRole_HasNoAccessToPlanning(string role)
    {
        // Arrange: a logged-in user who is not a specialist
        using var client = await AppointmentTestHelpers.LoggedInClientAsync(role);
        var date = AppointmentTestHelpers.MondayInFourWeeks();

        // Act
        var response = await AppointmentTestHelpers.RequestPlanningAsync(client, date);

        // Assert: only a specialist may see a planning (403 Forbidden)
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "No planning for another role.");
    }

    [TestMethod]
    [TestProperty("AFS-03", "Extra")]
    public async Task TC_AFS_13_SpecialistWithoutEmployeeDetails_GetsNotFound()
    {
        // Arrange: a user with the role Specialist, but without employee details
        using var client = await AppointmentTestHelpers.LoggedInClientAsync("Specialist");
        var date = AppointmentTestHelpers.MondayInFourWeeks();

        // Act
        var response = await AppointmentTestHelpers.RequestPlanningAsync(client, date);

        // Assert: 404 with a message, not an empty planning that looks like a free day
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode, "No planning without employee details.");
        Assert.AreEqual(NoEmployeeMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }
}
