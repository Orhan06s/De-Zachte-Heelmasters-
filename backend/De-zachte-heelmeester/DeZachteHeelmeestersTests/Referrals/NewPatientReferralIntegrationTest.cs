using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Validators;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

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
}
