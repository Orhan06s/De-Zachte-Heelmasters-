using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Validators;
using DeZachteHeelmeestersTests.Appointments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace DeZachteHeelmeestersTests.Referrals;

/// <summary>
/// VWZ-02: the huisarts refers a patient who is not in the system yet. Integration tests for test cases TC-VWZ-04 to TC-VWZ-06.
/// Uses POST /api/general-practitioner/referrals from VWZ-01, so these tests fail until VWZ-01 is in master.
/// </summary>
[TestClass]
public class NewPatientReferralIntegrationTest
{
    private const string ReferralsUrl = "/api/general-practitioner/referrals";
    private const string CareCode = "Z0001";
    // Text shown to the huisarts, so it stays in Dutch.
    private const string InvalidBsnMessage = "Vul een geldig BSN in.";

    // Sends a referral the same way as the form of the huisarts (multipart, field names from VWZ-01)
    private static Task<HttpResponseMessage> PlaceReferralAsync(HttpClient client, string bsn)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(bsn), "patientBsn" },
            { new StringContent(CareCode), "careCode" },
            { new StringContent("Pijn op de borst."), "explanation" }
        };
        return client.PostAsync(ReferralsUrl, form);
    }

    // Reads straight from the test database, because the API has no endpoint to look up patients
    private static async Task<List<Patient>> GetPatientsAsync(string bsn)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Patients.Where(p => p.BSN == bsn).ToListAsync();
    }

    private static async Task<List<Referral>> GetReferralsAsync(string bsn)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Referrals.Where(r => r.PatientBSN == bsn).ToListAsync();
    }

    // The database only accepts a BSN that passes the elfproef (CK_Patients_BSN)
    private static string CreateValidBsn()
    {
        while (true)
        {
            var bsn = Random.Shared.Next(100_000_000, 1_000_000_000).ToString();
            if (BsnValidator.IsValid(bsn))
            {
                return bsn;
            }
        }
    }

    // Adds a patient straight to the test database, like a patient who is already in the system
    private static async Task CreatePatientAsync(string bsn)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Patients.Add(new Patient { BSN = bsn, FirstName = "Bestaande", LastName = "Patiënt" });
        await db.SaveChangesAsync();
    }

    // Error response of the API, one message per field (from VWZ-01)
    private sealed record ErrorItem(string Field, string Message);
    private sealed record ErrorsResponse(List<ErrorItem> Errors);

    [TestMethod]
    [TestProperty("VWZ-02", "AC1")]
    public async Task TC_VWZ_04_UnknownBsn_CreatesPatientWithoutAccount()
    {
        // Arrange: a valid BSN that is not in the system yet
        using var client = await AppointmentTestHelpers.LoggedInClientAsync("Huisarts");
        var bsn = CreateValidBsn();

        // Act
        var response = await PlaceReferralAsync(client, bsn);

        // Assert: the patient now exists without an account and the referral belongs to him
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, "The referral should be placed (201).");

        var patients = await GetPatientsAsync(bsn);
        Assert.HasCount(1, patients, "Exactly one patient should be created.");
        Assert.IsNull(patients[0].UserId, "The new patient has no account yet.");

        var referrals = await GetReferralsAsync(bsn);
        Assert.HasCount(1, referrals, "The referral should belong to the new patient.");
        Assert.AreEqual(CareCode, referrals[0].CareCode);
    }

    [TestMethod]
    [TestProperty("VWZ-02", "AC2")]
    public async Task TC_VWZ_05_KnownBsn_UsesExistingPatient()
    {
        // Arrange: the patient is already in the system
        using var client = await AppointmentTestHelpers.LoggedInClientAsync("Huisarts");
        var bsn = CreateValidBsn();
        await CreatePatientAsync(bsn);

        // Act
        var response = await PlaceReferralAsync(client, bsn);

        // Assert: still the same patient, and the referral belongs to him
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, "The referral should be placed (201).");

        var patients = await GetPatientsAsync(bsn);
        Assert.HasCount(1, patients, "No new patient should be created.");
        Assert.AreEqual("Bestaande", patients[0].FirstName, "The existing patient should stay the same.");

        var referrals = await GetReferralsAsync(bsn);
        Assert.HasCount(1, referrals, "The referral should belong to the existing patient.");
    }

    [TestMethod]
    [TestProperty("VWZ-02", "AC3")]
    [DataRow("")]
    [DataRow("123456789")]
    public async Task TC_VWZ_06_MissingOrInvalidBsn_ShowsErrorAndSavesNothing(string bsn)
    {
        // Arrange
        using var client = await AppointmentTestHelpers.LoggedInClientAsync("Huisarts");

        // Act
        var response = await PlaceReferralAsync(client, bsn);

        // Assert: the error is shown at the BSN
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, "The referral should be refused (400).");
        var body = await response.Content.ReadFromJsonAsync<ErrorsResponse>();
        Assert.IsNotNull(body);
        var bsnError = body.Errors.SingleOrDefault(e => e.Field == "patientBsn");
        Assert.IsNotNull(bsnError, "The error should be shown at the BSN.");
        Assert.AreEqual(InvalidBsnMessage, bsnError.Message);

        // Nothing is saved
        Assert.HasCount(0, await GetPatientsAsync(bsn), "No patient should be created.");
        Assert.HasCount(0, await GetReferralsAsync(bsn), "No referral should be created.");
    }

    [TestMethod]
    [TestProperty("VWZ-01", "Role check")]
    [DataRow("Patient")]
    [DataRow("Specialist")]
    public async Task TC_VWZ_08_OtherRole_CannotPlaceReferral(string role)
    {
        // Arrange
        var client = await AppointmentTestHelpers.LoggedInClientAsync(role);
        var bsn = CreateValidBsn();

        // Act
        var response = await PlaceReferralAsync(client, bsn);

        // Assert
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.HasCount(0, await GetReferralsAsync(bsn));
    }
}
