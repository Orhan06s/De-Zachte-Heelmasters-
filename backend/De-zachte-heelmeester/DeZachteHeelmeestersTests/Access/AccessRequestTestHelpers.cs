using DeZachteHeelmeestersTests.Appointments;
using System.Net;
using System.Net.Http.Json;

namespace DeZachteHeelmeestersTests.Access;

/// <summary>
/// Shared steps for the access request tests (TOE-02).
/// </summary>
public static class AccessRequestTestHelpers
{
    private const string RequestsUrl = "/api/access-requests";

    /// <summary>
    /// Asks access to the medical record of a patient. Takes a client, so a test can also try it with another role.
    /// </summary>
    public static Task<HttpResponseMessage> RequestAccessAsync(HttpClient client, string patientBsn) =>
        client.PostAsJsonAsync(RequestsUrl, new { patientBsn });

    public static Task<HttpResponseMessage> ApproveAsync(TestPatient patient, int requestId) =>
        patient.Client.PostAsync($"{RequestsUrl}/{requestId}/approve", null);

    public static Task<HttpResponseMessage> DenyAsync(TestPatient patient, int requestId) =>
        patient.Client.PostAsync($"{RequestsUrl}/{requestId}/deny", null);

    /// <summary>
    /// Gets the open requests of the logged-in patient.
    /// </summary>
    public static async Task<List<ReceivedRequestItem>> GetReceivedAsync(TestPatient patient)
    {
        var response = await patient.Client.GetAsync($"{RequestsUrl}/received");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Getting the received requests should succeed.");

        var requests = await response.Content.ReadFromJsonAsync<List<ReceivedRequestItem>>();
        Assert.IsNotNull(requests);

        return requests;
    }

    /// <summary>
    /// Gets what the specialist sees about his request for this patient: the status and if he has access.
    /// </summary>
    public static async Task<SentRequestItem> GetSentAsync(TestSpecialist specialist, TestPatient patient)
    {
        var response = await specialist.Client.GetAsync($"{RequestsUrl}/sent");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Getting the sent requests should succeed.");

        var requests = await response.Content.ReadFromJsonAsync<List<SentRequestItem>>();
        Assert.IsNotNull(requests);

        return requests.Single(r => r.PatientBsn == patient.Bsn);
    }

    /// <summary>
    /// The patient books an appointment with the specialist. Without it the specialist cannot ask access.
    /// </summary>
    public static async Task MakeAppointmentAsync(TestSpecialist specialist, TestPatient patient, string startTime = "10:00")
    {
        var referralId = await AppointmentTestHelpers.CreateReferralAsync(patient, "Z0001");
        var booking = await AppointmentTestHelpers.BookAsync(
            patient, referralId, specialist.EmployeeId, AppointmentTestHelpers.MondayInFourWeeks(), startTime);
        Assert.AreEqual(HttpStatusCode.Created, booking.StatusCode, "Booking should succeed first (201).");
    }

    /// <summary>
    /// The patient cancels his only appointment.
    /// </summary>
    public static async Task CancelAppointmentAsync(TestPatient patient)
    {
        var appointments = await patient.Client.GetFromJsonAsync<List<MyAppointmentItem>>("/api/appointments/mine");
        Assert.IsNotNull(appointments);

        var cancelled = await patient.Client.DeleteAsync($"/api/appointments/{appointments.Single().AppointmentId}");
        Assert.AreEqual(HttpStatusCode.NoContent, cancelled.StatusCode, "Cancelling should succeed first (204).");
    }

    /// <summary>
    /// The patient has an appointment, the specialist asks access and the patient gets the request. Returns the id of the request.
    /// </summary>
    public static async Task<int> PlaceRequestAsync(TestSpecialist specialist, TestPatient patient)
    {
        await MakeAppointmentAsync(specialist, patient);
        var response = await RequestAccessAsync(specialist.Client, patient.Bsn);
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, "The request should be saved first (201).");

        var received = await GetReceivedAsync(patient);
        return received.Single().Id;
    }
}
