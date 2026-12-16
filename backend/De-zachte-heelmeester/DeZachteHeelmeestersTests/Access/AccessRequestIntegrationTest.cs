using DeZachteHeelmeestersTests.Appointments;
using System.Net;

namespace DeZachteHeelmeestersTests.Access;

/// <summary>
/// TOE-02: a specialist asks access to a medical record and the patient answers.
/// Integration tests for test case TC-TOE-06.
/// </summary>
[TestClass]
public class AccessRequestIntegrationTest
{
    [TestMethod]
    [TestProperty("TOE-02", "AC1")]
    public async Task TC_TOE_06_SpecialistRequestsAccess_PatientSeesRequest()
    {
        // Arrange: a specialist without access
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();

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
}
