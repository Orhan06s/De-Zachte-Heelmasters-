using System.Net;
using System.Net.Http.Json;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// AFS-05 Medewerker verzet een afspraak.
/// Integration tests for the acceptance criteria (TC-AFS-24 = AC2). The other tests get a TC number when the numbers of AFS-04 are fixed.
/// Z0001 "Consult hart" takes 3 quarters, so 10:00 runs until 10:45.
/// </summary>
[TestClass]
public class EmployeeRescheduleIntegrationTest
{
    private const string AgendasUrl = "/api/employee/agendas";
    private const string AppointmentsUrl = "/api/employee/appointments";

    // Text shown to the employee, so it stays in Dutch.
    private const string SlotNotAvailableMessage = "Dit moment is niet meer vrij.";

    [TestMethod]
    [TestProperty("AFS-05", "AC1")]
    public async Task AFS05_OpenAgendas_ShowAppointmentsOfAllSpecialists()
    {
        // Arrange: two patients each have an appointment with another specialist on the same day
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        var (_, firstSpecialistId) = await BookedAppointmentAsync(date, "10:00");
        var (_, secondSpecialistId) = await BookedAppointmentAsync(date, "11:00");
        using var employee = await AppointmentTestHelpers.LoggedInClientAsync("Medewerker");

        // Act
        var agendas = await GetAgendasAsync(employee, date);

        // Assert: the employee sees both appointments, not only those of one specialist
        Assert.AreEqual("10:00", agendas.Single(a => a.SpecialistId == firstSpecialistId).StartTime);
        Assert.AreEqual("11:00", agendas.Single(a => a.SpecialistId == secondSpecialistId).StartTime);
    }

    [TestMethod]
    [TestProperty("AFS-05", "AC2")]
    public async Task TC_AFS_24_Reschedule_ToFreeMomentWithOtherSpecialist_MovesAppointment()
    {
        // Arrange: an appointment at 10:00 and a colleague with the same specialization who is free
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        var (appointmentId, absentSpecialistId) = await BookedAppointmentAsync(date, "10:00");
        var colleagueId = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        using var employee = await AppointmentTestHelpers.LoggedInClientAsync("Medewerker");

        // Act
        var response = await RescheduleAsync(employee, appointmentId, colleagueId, date, "14:00");

        // Assert: the same appointment is now with the colleague at 14:00, the absent specialist has nothing left
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        var agendas = await GetAgendasAsync(employee, date);
        var moved = agendas.Single(a => a.AppointmentId == appointmentId);
        Assert.AreEqual(colleagueId, moved.SpecialistId);
        Assert.AreEqual("14:00", moved.StartTime);
        Assert.IsFalse(agendas.Any(a => a.SpecialistId == absentSpecialistId), "The old moment should be free.");
    }

    [TestMethod]
    [TestProperty("AFS-05", "AC3")]
    public async Task AFS05_Reschedule_ToTakenMoment_IsRefusedAndUnchanged()
    {
        // Arrange: an appointment at 10:00, and a colleague who already has a patient at 14:00
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        var (appointmentId, specialistId) = await BookedAppointmentAsync(date, "10:00");
        var (_, colleagueId) = await BookedAppointmentAsync(date, "14:00");
        using var employee = await AppointmentTestHelpers.LoggedInClientAsync("Medewerker");

        // Act
        var response = await RescheduleAsync(employee, appointmentId, colleagueId, date, "14:00");

        // Assert: a message that the moment is taken, the appointment stays on the old moment
        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual(SlotNotAvailableMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
        var unchanged = (await GetAgendasAsync(employee, date)).Single(a => a.AppointmentId == appointmentId);
        Assert.AreEqual(specialistId, unchanged.SpecialistId);
        Assert.AreEqual("10:00", unchanged.StartTime);
    }

    [TestMethod]
    [TestProperty("AFS-05", "AC2")]
    public async Task AFS05_AvailableMoments_ShowColleagueButNotTakenTime()
    {
        // Arrange: an appointment at 10:00, and a colleague who already has a patient at 14:00
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        var (appointmentId, specialistId) = await BookedAppointmentAsync(date, "10:00");
        var (_, colleagueId) = await BookedAppointmentAsync(date, "14:00");
        using var employee = await AppointmentTestHelpers.LoggedInClientAsync("Medewerker");

        // Act
        var slots = await GetAvailableAsync(employee, appointmentId, date);

        // Assert: the colleague is free at 9:00 but not at 14:00. The current moment is not offered, but it does not block the times around it.
        Assert.IsTrue(slots.Any(s => s.SpecialistId == colleagueId && s.StartTime == "09:00"), "The colleague should be free at 09:00.");
        Assert.IsFalse(slots.Any(s => s.SpecialistId == colleagueId && s.StartTime == "14:00"), "14:00 is taken at the colleague.");
        Assert.IsFalse(slots.Any(s => s.SpecialistId == specialistId && s.StartTime == "10:00"),
            "The current moment of the appointment is no new moment, so it should not be offered.");
        var overlappingTime = slots.Single(s => s.SpecialistId == specialistId && s.StartTime == "09:30");
        Assert.IsFalse(overlappingTime.OverlapsOwnAppointment, "The appointment that is moved should not block its own time.");
    }

    [TestMethod]
    [TestProperty("AFS-05", "DoD")]
    [DataRow("Patient")]
    [DataRow("Specialist")]
    [DataRow("Huisarts")]
    public async Task AFS05_OtherRole_HasNoAccessToAgendas(string role)
    {
        // Arrange: a logged-in user who is not an employee
        using var client = await AppointmentTestHelpers.LoggedInClientAsync(role);
        var date = AppointmentTestHelpers.MondayInFourWeeks();

        // Act
        var response = await client.GetAsync($"{AgendasUrl}?date={date:yyyy-MM-dd}");

        // Assert: only an employee may see the agendas of all specialists (403 Forbidden)
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "No agendas for another role.");
    }

    // A new patient books a Z0001 appointment with a new cardiologist. Returns the appointment and the specialist.
    private static async Task<(int AppointmentId, int SpecialistId)> BookedAppointmentAsync(DateOnly date, string startTime)
    {
        var specialistId = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var referralId = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");

        var booking = await AppointmentTestHelpers.BookAsync(patient, referralId, specialistId, date, startTime);
        Assert.AreEqual(HttpStatusCode.Created, booking.StatusCode, "Booking should succeed first.");

        var appointments = await AppointmentTestHelpers.GetAppointmentsAsync(specialistId, date);
        return (appointments.Single().AppointmentId, specialistId);
    }

    private static async Task<List<AgendaItem>> GetAgendasAsync(HttpClient employee, DateOnly date)
    {
        var response = await employee.GetAsync($"{AgendasUrl}?date={date:yyyy-MM-dd}");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Getting the agendas should succeed.");

        var agendas = await response.Content.ReadFromJsonAsync<List<AgendaItem>>();
        Assert.IsNotNull(agendas);

        return agendas;
    }

    private static async Task<List<SlotItem>> GetAvailableAsync(HttpClient employee, int appointmentId, DateOnly date)
    {
        var response = await employee.GetAsync($"{AppointmentsUrl}/{appointmentId}/available?from={date:yyyy-MM-dd}&to={date:yyyy-MM-dd}");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Getting the free moments should succeed.");

        var slots = await response.Content.ReadFromJsonAsync<List<SlotItem>>();
        Assert.IsNotNull(slots);

        return slots;
    }

    private static Task<HttpResponseMessage> RescheduleAsync(HttpClient employee, int appointmentId, int specialistId, DateOnly date, string startTime) =>
        employee.PutAsJsonAsync($"{AppointmentsUrl}/{appointmentId}", new
        {
            specialistId,
            date = date.ToString("yyyy-MM-dd"),
            startTime
        });
}
