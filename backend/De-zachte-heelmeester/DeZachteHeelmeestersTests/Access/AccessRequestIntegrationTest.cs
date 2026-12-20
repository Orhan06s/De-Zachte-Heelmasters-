using DeZachteHeelmeestersTests.Appointments;
using System.Net;

namespace DeZachteHeelmeestersTests.Access;

/// <summary>
/// TOE-02: a specialist asks access to a medical record and the patient answers.
/// Integration tests for test cases TC-TOE-06 to TC-TOE-08, TC-TOE-14 to TC-TOE-20, TC-TOE-25 and TC-TOE-26.
/// </summary>
[TestClass]
public class AccessRequestIntegrationTest
{
    // Texts shown to the user, so they stay in Dutch.
    private const string AlreadyHasAccessMessage = "Je hebt al toegang tot dit dossier.";
    private const string RequestNotFoundMessage = "Deze aanvraag is niet gevonden.";
    private const string AlreadyRequestedMessage = "Je hebt al toegang aangevraagd. De patiënt heeft nog niet geantwoord.";
    private const string PatientNotFoundMessage = "Je hebt geen afspraak met deze patiënt.";
    private const string AlreadyAnsweredMessage = "Je hebt deze aanvraag al beantwoord.";

    [TestMethod]
    [TestProperty("TOE-02", "AC1")]
    public async Task TC_TOE_06_SpecialistRequestsAccess_PatientSeesRequest()
    {
        // Arrange: a specialist without access, with an appointment with the patient
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        await AccessRequestTestHelpers.MakeAppointmentAsync(specialist, patient);

        // Act
        var response = await AccessRequestTestHelpers.RequestAccessAsync(specialist.Client, patient.Bsn);

        // Assert: the patient sees who asked, and the specialist has no access yet
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, "The request should be saved (201).");

        var received = await AccessRequestTestHelpers.GetReceivedAsync(patient);
        Assert.HasCount(1, received, "The patient should see the request.");
        Assert.AreEqual("Test specialist", received[0].RequestedByName);

        var sent = await AccessRequestTestHelpers.GetSentAsync(specialist, patient);
        Assert.AreEqual("Pending", sent.Status);
        Assert.IsFalse(sent.HasAccess, "Asking alone should not give access.");
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC2")]
    public async Task TC_TOE_07_PatientApproves_SpecialistHasAccess()
    {
        // Arrange
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var otherSpecialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var requestId = await AccessRequestTestHelpers.PlaceRequestAsync(specialist, patient);

        // Act
        var response = await AccessRequestTestHelpers.ApproveAsync(patient, requestId);

        // Assert: the specialist has access and the request is no longer open
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode, "Approving should succeed (204).");

        var sent = await AccessRequestTestHelpers.GetSentAsync(specialist, patient);
        Assert.AreEqual("Approved", sent.Status);
        Assert.IsTrue(sent.HasAccess, "The specialist should have access.");
        Assert.HasCount(0, await AccessRequestTestHelpers.GetReceivedAsync(patient), "The request should no longer be open.");

        // Asking again is not needed
        var again = await AccessRequestTestHelpers.RequestAccessAsync(specialist.Client, patient.Bsn);
        Assert.AreEqual(HttpStatusCode.Conflict, again.StatusCode);
        Assert.AreEqual(AlreadyHasAccessMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(again));

        // Only this specialist got access, another one still has to ask
        await AccessRequestTestHelpers.MakeAppointmentAsync(otherSpecialist, patient, "11:00");
        var other = await AccessRequestTestHelpers.RequestAccessAsync(otherSpecialist.Client, patient.Bsn);
        Assert.AreEqual(HttpStatusCode.Created, other.StatusCode, "Another specialist should not have access yet.");
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC3")]
    public async Task TC_TOE_08_PatientDenies_SpecialistHasNoAccess()
    {
        // Arrange
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var requestId = await AccessRequestTestHelpers.PlaceRequestAsync(specialist, patient);

        // Act
        var response = await AccessRequestTestHelpers.DenyAsync(patient, requestId);

        // Assert: the specialist sees the answer and has no access
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode, "Denying should succeed (204).");

        var sent = await AccessRequestTestHelpers.GetSentAsync(specialist, patient);
        Assert.AreEqual("Denied", sent.Status);
        Assert.IsFalse(sent.HasAccess, "The specialist should not have access.");
        Assert.HasCount(0, await AccessRequestTestHelpers.GetReceivedAsync(patient), "The request should no longer be open.");
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC2")]
    public async Task TC_TOE_14_OtherPatient_CannotSeeOrApproveRequest()
    {
        // Arrange: the request belongs to patient, not to otherPatient
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var otherPatient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var requestId = await AccessRequestTestHelpers.PlaceRequestAsync(specialist, patient);

        // Act
        var response = await AccessRequestTestHelpers.ApproveAsync(otherPatient, requestId);

        // Assert: nothing changed
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual(RequestNotFoundMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
        Assert.HasCount(0, await AccessRequestTestHelpers.GetReceivedAsync(otherPatient));

        var sent = await AccessRequestTestHelpers.GetSentAsync(specialist, patient);
        Assert.AreEqual("Pending", sent.Status);
        Assert.IsFalse(sent.HasAccess);
    }

    [TestMethod]
    [TestProperty("TOE-02", "Role check")]
    [DataRow("Patient")]
    [DataRow("Huisarts")]
    [DataRow("Medewerker")]
    [DataRow("Beheerder")]
    public async Task TC_TOE_15_OtherRole_CannotRequestAccess(string role)
    {
        // Arrange
        using var client = await AppointmentTestHelpers.LoggedInClientAsync(role);
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();

        // Act
        var response = await AccessRequestTestHelpers.RequestAccessAsync(client, patient.Bsn);

        // Assert
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.HasCount(0, await AccessRequestTestHelpers.GetReceivedAsync(patient), "No request should be saved.");
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC1")]
    public async Task TC_TOE_16_SecondRequest_WhileFirstIsOpen_IsRefused()
    {
        // Arrange
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        await AccessRequestTestHelpers.PlaceRequestAsync(specialist, patient);

        // Act
        var response = await AccessRequestTestHelpers.RequestAccessAsync(specialist.Client, patient.Bsn);

        // Assert: the patient still sees one request
        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual(AlreadyRequestedMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
        Assert.HasCount(1, await AccessRequestTestHelpers.GetReceivedAsync(patient));
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC1")]
    [DataRow("")]
    [DataRow("000000000")]
    public async Task TC_TOE_17_UnknownPatient_ShowsMessage(string bsn)
    {
        // Arrange
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();

        // Act
        var response = await AccessRequestTestHelpers.RequestAccessAsync(specialist.Client, bsn);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual(PatientNotFoundMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC3")]
    public async Task TC_TOE_18_AnsweredRequest_CannotBeAnsweredAgain()
    {
        // Arrange: the patient already denied the request
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var requestId = await AccessRequestTestHelpers.PlaceRequestAsync(specialist, patient);
        var denied = await AccessRequestTestHelpers.DenyAsync(patient, requestId);
        Assert.AreEqual(HttpStatusCode.NoContent, denied.StatusCode, "Denying should succeed first (204).");

        // Act: for example from an old tab
        var response = await AccessRequestTestHelpers.ApproveAsync(patient, requestId);

        // Assert: the first answer stays
        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual(AlreadyAnsweredMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));

        var sent = await AccessRequestTestHelpers.GetSentAsync(specialist, patient);
        Assert.AreEqual("Denied", sent.Status);
        Assert.IsFalse(sent.HasAccess);
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC2")]
    public async Task TC_TOE_19_PatientWithdrawsAccess_SpecialistCanAskAgain()
    {
        // Arrange: the patient approved the request
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var requestId = await AccessRequestTestHelpers.PlaceRequestAsync(specialist, patient);
        var approved = await AccessRequestTestHelpers.ApproveAsync(patient, requestId);
        Assert.AreEqual(HttpStatusCode.NoContent, approved.StatusCode, "Approving should succeed first (204).");

        // Act: the patient withdraws the access on his own list (TOE-01)
        var withdrawn = await patient.Client.DeleteAsync($"/api/patient/access/{specialist.EmployeeId}");

        // Assert: the answer stays, but the access is gone
        Assert.AreEqual(HttpStatusCode.NoContent, withdrawn.StatusCode, "Withdrawing should succeed (204).");

        var sent = await AccessRequestTestHelpers.GetSentAsync(specialist, patient);
        Assert.AreEqual("Approved", sent.Status);
        Assert.IsFalse(sent.HasAccess, "The specialist should no longer have access.");

        // The specialist can ask again
        var again = await AccessRequestTestHelpers.RequestAccessAsync(specialist.Client, patient.Bsn);
        Assert.AreEqual(HttpStatusCode.Created, again.StatusCode, "Asking again should be possible (201).");
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC3")]
    public async Task TC_TOE_20_PatientDeniesAfterGivingAccess_SpecialistHasNoAccess()
    {
        // Arrange: the request is still open when the patient gives access on his own list (TOE-01)
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var requestId = await AccessRequestTestHelpers.PlaceRequestAsync(specialist, patient);
        var granted = await patient.Client.PostAsync($"/api/patient/access/{specialist.EmployeeId}", null);
        Assert.AreEqual(HttpStatusCode.NoContent, granted.StatusCode, "Giving access should succeed first (204).");

        // Act
        var response = await AccessRequestTestHelpers.DenyAsync(patient, requestId);

        // Assert: the last answer of the patient counts
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode, "Denying should succeed (204).");

        var sent = await AccessRequestTestHelpers.GetSentAsync(specialist, patient);
        Assert.AreEqual("Denied", sent.Status);
        Assert.IsFalse(sent.HasAccess, "The specialist should not have access after the patient denied.");
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC1")]
    public async Task TC_TOE_25_PatientGaveAccessWithoutRequest_SpecialistSeesAccess()
    {
        // Arrange
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();

        // Act: the patient gives access on his own list (TOE-01), the specialist never asked
        var granted = await patient.Client.PostAsync($"/api/patient/access/{specialist.EmployeeId}", null);

        // Assert: the specialist sees that he has access, so he does not have to ask
        Assert.AreEqual(HttpStatusCode.NoContent, granted.StatusCode, "Giving access should succeed (204).");

        var sent = await AccessRequestTestHelpers.GetSentAsync(specialist, patient);
        Assert.IsNull(sent.Status, "There is no request.");
        Assert.IsTrue(sent.HasAccess, "The specialist should see that he has access.");
    }

    [TestMethod]
    [TestProperty("TOE-02", "AC1")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task TC_TOE_26_NoAppointmentWithPatient_IsRefused(bool hasCancelledAppointment)
    {
        // Arrange: no appointment at all, or only a cancelled one
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        if (hasCancelledAppointment)
        {
            await AccessRequestTestHelpers.MakeAppointmentAsync(specialist, patient);
            await AccessRequestTestHelpers.CancelAppointmentAsync(patient);
        }

        // Act
        var response = await AccessRequestTestHelpers.RequestAccessAsync(specialist.Client, patient.Bsn);

        // Assert: the same answer as for an unknown BSN (TC-TOE-17), so the specialist cannot find out who is a patient
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual(PatientNotFoundMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
        Assert.HasCount(0, await AccessRequestTestHelpers.GetReceivedAsync(patient), "No request should be saved.");
    }
}
