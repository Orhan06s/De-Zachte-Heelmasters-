using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Validators;
using DeZachteHeelmeestersTests.Appointments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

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
}
