using System.Net;
using System.Net.Http.Json;
using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.Extensions.DependencyInjection;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// AFS-04 Patiënt annuleert of verzet afspraak, test cases TC-AFS-18 to TC-AFS-26 from the test plan.
/// Z0001 "Consult hart" takes 3 quarters, so 11:00 runs until 11:45. Z0008 "Operatie hart" takes 4 quarters.
/// </summary>
[TestClass]
public class CancelOrRescheduleIntegrationTest
{
    private const string MyAppointmentsUrl = "/api/appointments/mine";
    private const string AppointmentsUrl = "/api/appointments";

    // Text shown to the patient, so it stays in Dutch.
    private const string AlreadyStartedMessage = "Deze afspraak is al begonnen of voorbij.";
    private const string PatientAlreadyBookedMessage = "Je hebt op dit moment al een afspraak.";

    // AC1: the appointment is gone and the moment is free again
    [TestMethod]
    [TestProperty("AFS-04", "AC1")]
    public async Task TC_AFS_18_Cancel_FutureAppointment_IsGoneAndMomentIsFree()
    {
        var (patient, referralId, specialistId, date) = await BookedPatientAsync("11:00");
        using var _ = patient;
        var appointment = await SingleAppointmentAsync(patient);

        var cancel = await patient.Client.DeleteAsync($"{AppointmentsUrl}/{appointment.AppointmentId}");

        Assert.AreEqual(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.AreEqual(0, (await GetMyAppointmentsAsync(patient)).Count, "The cancelled appointment should be gone.");
        var startTimes = await AppointmentTestHelpers.GetStartTimesAsync(patient, referralId, specialistId, date);
        CollectionAssert.Contains(startTimes, "11:00", "The moment should be free again.");
    }

    // AC2: the appointment is on the new moment and the old moment is free
    [TestMethod]
    [TestProperty("AFS-04", "AC2")]
    public async Task TC_AFS_19_Reschedule_FutureAppointment_MovesAndOldMomentIsFree()
    {
        var (patient, referralId, specialistId, date) = await BookedPatientAsync("11:00");
        using var _ = patient;
        var appointment = await SingleAppointmentAsync(patient);

        var reschedule = await RescheduleAsync(patient, appointment.AppointmentId, specialistId, date, "13:00");

        Assert.AreEqual(HttpStatusCode.NoContent, reschedule.StatusCode);
        var moved = await SingleAppointmentAsync(patient);
        Assert.AreEqual(appointment.AppointmentId, moved.AppointmentId, "It should be the same appointment.");
        Assert.AreEqual("13:00", moved.StartTime);

        var startTimes = await AppointmentTestHelpers.GetStartTimesAsync(patient, referralId, specialistId, date);
        CollectionAssert.Contains(startTimes, "11:00", "The old moment should be free.");
        CollectionAssert.DoesNotContain(startTimes, "13:00", "The new moment should be taken.");
    }

    // AC2: moving a little later overlaps only the patient's own appointment, so that is allowed
    [TestMethod]
    [TestProperty("AFS-04", "AC2")]
    public async Task TC_AFS_20_Reschedule_OverlappingOwnOldMoment_IsAllowed()
    {
        var (patient, _, specialistId, date) = await BookedPatientAsync("11:00");
        using var __ = patient;
        var appointment = await SingleAppointmentAsync(patient);

        var reschedule = await RescheduleAsync(patient, appointment.AppointmentId, specialistId, date, "11:15");

        Assert.AreEqual(HttpStatusCode.NoContent, reschedule.StatusCode);
        Assert.AreEqual("11:15", (await SingleAppointmentAsync(patient)).StartTime);
    }

    // AC2: a moment that another patient already has cannot be chosen, and nothing changes
    [TestMethod]
    [TestProperty("AFS-04", "AC2")]
    public async Task TC_AFS_21_Reschedule_ToTakenMoment_IsRefusedAndUnchanged()
    {
        var (patient, _, specialistId, date) = await BookedPatientAsync("11:00");
        using var _ = patient;
        using var other = await AppointmentTestHelpers.LoggedInPatientAsync();
        var otherReferral = await AppointmentTestHelpers.CreateReferralAsync(other, "Z0001");
        var otherBooking = await AppointmentTestHelpers.BookAsync(other, otherReferral, specialistId, date, "13:00");
        Assert.AreEqual(HttpStatusCode.Created, otherBooking.StatusCode);
        var appointment = await SingleAppointmentAsync(patient);

        var reschedule = await RescheduleAsync(patient, appointment.AppointmentId, specialistId, date, "13:00");

        Assert.AreEqual(HttpStatusCode.Conflict, reschedule.StatusCode);
        Assert.AreEqual("11:00", (await SingleAppointmentAsync(patient)).StartTime, "The appointment should not change.");
    }

    // AC2: the patient cannot be at two places at the same time, also not after rescheduling (like AFS-01 AC6)
    [TestMethod]
    [TestProperty("AFS-04", "AC2")]
    public async Task TC_AFS_22_Reschedule_OverlappingOtherOwnAppointment_IsRefusedAndUnchanged()
    {
        var (patient, _, specialistId, date) = await BookedPatientAsync("11:00");
        using var _ = patient;
        var otherSpecialistId = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        var surgeryReferral = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0008");
        var surgery = await AppointmentTestHelpers.BookAsync(patient, surgeryReferral, otherSpecialistId, date, "13:00");
        Assert.AreEqual(HttpStatusCode.Created, surgery.StatusCode, "Booking the second appointment should succeed first.");
        var consult = (await GetMyAppointmentsAsync(patient)).Single(a => a.StartTime == "11:00");

        var reschedule = await RescheduleAsync(patient, consult.AppointmentId, specialistId, date, "13:15");

        Assert.AreEqual(HttpStatusCode.Conflict, reschedule.StatusCode);
        Assert.AreEqual(PatientAlreadyBookedMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(reschedule));
        var after = (await GetMyAppointmentsAsync(patient)).Single(a => a.AppointmentId == consult.AppointmentId);
        Assert.AreEqual("11:00", after.StartTime, "The appointment should not change.");
    }

    // AC2: when rescheduling, the calendar shows the own moment as free and not as "al gepland"
    [TestMethod]
    [TestProperty("AFS-04", "AC2")]
    public async Task TC_AFS_23_SlotsWhenRescheduling_OwnMomentIsFreeAndNotMarked()
    {
        var (patient, referralId, specialistId, date) = await BookedPatientAsync("11:00");
        using var _ = patient;

        var normal = await GetSlotsAsync(patient, referralId, date, reschedule: false);
        var rescheduling = await GetSlotsAsync(patient, referralId, date, reschedule: true);

        Assert.IsFalse(normal.Any(s => s.SpecialistId == specialistId && s.StartTime == "11:00"),
            "Without rescheduling the own moment is taken.");
        var ownMoment = rescheduling.SingleOrDefault(s => s.SpecialistId == specialistId && s.StartTime == "11:00");
        Assert.IsNotNull(ownMoment, "When rescheduling the own moment should be free.");
        Assert.IsFalse(ownMoment.OverlapsOwnAppointment, "The appointment that moves should not count as already planned.");
        Assert.IsFalse(rescheduling.Any(s => s.OverlapsOwnAppointment), "No moment should overlap the appointment that moves.");
    }

    // AC3: an appointment that has started cannot be cancelled, and stays as it is
    [TestMethod]
    [TestProperty("AFS-04", "AC3")]
    public async Task TC_AFS_24_Cancel_StartedAppointment_IsRefusedAndUnchanged()
    {
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var appointmentId = await CreatePastAppointmentAsync(patient);

        var mine = await SingleAppointmentAsync(patient);
        var cancel = await patient.Client.DeleteAsync($"{AppointmentsUrl}/{appointmentId}");

        Assert.IsFalse(mine.CanChange, "The buttons should not be usable.");
        Assert.AreEqual(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.AreEqual(AlreadyStartedMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(cancel));
        Assert.AreEqual(1, (await GetMyAppointmentsAsync(patient)).Count, "The appointment should not change.");
    }

    // AC3: an appointment that has started cannot be rescheduled, and stays as it is
    [TestMethod]
    [TestProperty("AFS-04", "AC3")]
    public async Task TC_AFS_25_Reschedule_StartedAppointment_IsRefusedAndUnchanged()
    {
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var appointmentId = await CreatePastAppointmentAsync(patient);
        var before = await SingleAppointmentAsync(patient);

        var reschedule = await RescheduleAsync(patient, appointmentId, before.SpecialistId,
            AppointmentTestHelpers.MondayInFourWeeks(), "13:00");

        Assert.AreEqual(HttpStatusCode.Conflict, reschedule.StatusCode);
        Assert.AreEqual(AlreadyStartedMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(reschedule));
        Assert.AreEqual(before.Date, (await SingleAppointmentAsync(patient)).Date, "The appointment should not change.");
    }

    // A patient cannot cancel the appointment of someone else
    [TestMethod]
    public async Task TC_AFS_26_Cancel_AppointmentOfOtherPatient_IsNotFound()
    {
        var (owner, _, _, _) = await BookedPatientAsync("11:00");
        using var _ = owner;
        using var other = await AppointmentTestHelpers.LoggedInPatientAsync();
        var appointment = await SingleAppointmentAsync(owner);

        var cancel = await other.Client.DeleteAsync($"{AppointmentsUrl}/{appointment.AppointmentId}");

        Assert.AreEqual(HttpStatusCode.NotFound, cancel.StatusCode);
        Assert.AreEqual(1, (await GetMyAppointmentsAsync(owner)).Count, "The appointment of the owner should not change.");
    }

    // A logged-in patient with a booked Z0001 appointment on a Monday in four weeks, with his own specialist
    private static async Task<(TestPatient Patient, int ReferralId, int SpecialistId, DateOnly Date)> BookedPatientAsync(string startTime)
    {
        var specialistId = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        var date = AppointmentTestHelpers.MondayInFourWeeks();
        var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var referralId = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");

        var booking = await AppointmentTestHelpers.BookAsync(patient, referralId, specialistId, date, startTime);
        Assert.AreEqual(HttpStatusCode.Created, booking.StatusCode, "Booking should succeed first.");

        return (patient, referralId, specialistId, date);
    }

    // An appointment of yesterday, written straight to the database, because the API does not book in the past
    private static async Task<int> CreatePastAppointmentAsync(TestPatient patient)
    {
        var specialistId = await AppointmentTestHelpers.CreateSpecialistAsync("Cardiologie");
        var referralId = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");

        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var timeSlot = new TimeSlot
        {
            EmployeeId = specialistId,
            Date = DateTime.Today.AddDays(-1),
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(10, 45, 0)
        };
        var appointment = new Appointment { PatientBSN = patient.Bsn, ReferralId = referralId };
        timeSlot.Appointments.Add(appointment);
        db.TimeSlots.Add(timeSlot);
        await db.SaveChangesAsync();

        return appointment.AppointmentId;
    }

    private static Task<HttpResponseMessage> RescheduleAsync(TestPatient patient, int appointmentId, int specialistId, DateOnly date, string startTime) =>
        patient.Client.PutAsJsonAsync($"{AppointmentsUrl}/{appointmentId}", new
        {
            specialistId,
            date = date.ToString("yyyy-MM-dd"),
            startTime
        });

    private static async Task<List<SlotItem>> GetSlotsAsync(TestPatient patient, int referralId, DateOnly date, bool reschedule)
    {
        var url = $"{AppointmentsUrl}/available?referralId={referralId}&from={date:yyyy-MM-dd}&to={date:yyyy-MM-dd}";
        var response = await patient.Client.GetAsync(reschedule ? url + "&reschedule=true" : url);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Getting the available slots should succeed.");

        var slots = await response.Content.ReadFromJsonAsync<List<SlotItem>>();
        Assert.IsNotNull(slots);

        return slots;
    }

    private static async Task<List<MyAppointmentItem>> GetMyAppointmentsAsync(TestPatient patient)
    {
        var response = await patient.Client.GetAsync(MyAppointmentsUrl);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Getting my appointments should succeed.");

        var appointments = await response.Content.ReadFromJsonAsync<List<MyAppointmentItem>>();
        Assert.IsNotNull(appointments);

        return appointments;
    }

    private static async Task<MyAppointmentItem> SingleAppointmentAsync(TestPatient patient)
    {
        var appointments = await GetMyAppointmentsAsync(patient);
        Assert.AreEqual(1, appointments.Count, "The patient should have exactly one appointment.");

        return appointments[0];
    }
}