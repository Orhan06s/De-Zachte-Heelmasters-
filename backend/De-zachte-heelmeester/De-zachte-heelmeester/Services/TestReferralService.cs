using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using Microsoft.Extensions.Options;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// Test data on the test and acceptance site: a patient who logs in always has a referral to make an appointment with.
/// Only works when TestData:ReferralsOnLogin is true, so never on production.
/// </summary>
public class TestReferralService : ITestReferralService
{
    // Z0001 "Consult hart" and Z0008 "Operatie hart", like the test patients in DbSeeder
    private static readonly string[] CareCodes = ["Z0001", "Z0008"];

    private readonly IPatientRepository _patientRepository;
    private readonly IReferralRepository _referralRepository;
    private readonly TimeProvider _clock;
    private readonly TestDataOptions _testData;

    public TestReferralService(
        IPatientRepository patientRepository,
        IReferralRepository referralRepository,
        TimeProvider clock,
        IOptions<TestDataOptions> testData)
    {
        _patientRepository = patientRepository;
        _referralRepository = referralRepository;
        _clock = clock;
        _testData = testData.Value;
    }

    /// <summary>
    /// Gives the patient new referrals when he has no referral left without an appointment.
    /// A user who is not a patient gets nothing.
    /// </summary>
    public async Task AddReferralsIfNeededAsync(string userId)
    {
        if (!_testData.ReferralsOnLogin)
        {
            return;
        }

        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return;
        }

        var referrals = await _referralRepository.GetByPatientBsnAsync(patient.BSN);
        var appointments = await _referralRepository.GetActiveAppointmentsAsync(patient.BSN);
        var hasOpenReferral = referrals.Any(r => !appointments.Any(a => a.ReferralId == r.ReferralId));
        if (hasOpenReferral)
        {
            return;
        }

        foreach (var careCode in CareCodes)
        {
            await _referralRepository.AddAsync(new Referral
            {
                PatientBSN = patient.BSN,
                CareCode = careCode,
                CreatedAt = _clock.GetUtcNow().UtcDateTime
            });
        }
    }
}