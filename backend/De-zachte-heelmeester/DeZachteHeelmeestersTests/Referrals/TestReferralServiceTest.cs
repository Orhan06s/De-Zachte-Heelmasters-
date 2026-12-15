using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;
using Microsoft.Extensions.Options;
using Moq;

namespace DeZachteHeelmeestersTests.Referrals;

/// <summary>
/// Test data on the test and acceptance site: a patient who logs in always has a referral to make an appointment with.
/// </summary>
[TestClass]
public class TestReferralServiceTest
{
    private const string UserId = "user-1";
    private const string Bsn = "123456782";

    private Mock<IPatientRepository> _patients = null!;
    private Mock<IReferralRepository> _referrals = null!;
    private List<Referral> _added = null!;

    [TestInitialize]
    public void Setup()
    {
        _patients = new Mock<IPatientRepository>();
        _referrals = new Mock<IReferralRepository>();
        _added = new List<Referral>();

        _patients.Setup(p => p.GetByUserIdAsync(UserId)).ReturnsAsync(new Patient { BSN = Bsn, UserId = UserId });
        _referrals.Setup(r => r.GetByPatientBsnAsync(Bsn)).ReturnsAsync(new List<Referral>());
        _referrals.Setup(r => r.GetActiveAppointmentsAsync(Bsn)).ReturnsAsync(new List<Appointment>());
        _referrals.Setup(r => r.AddAsync(It.IsAny<Referral>()))
            .Callback<Referral>(referral => _added.Add(referral))
            .Returns(Task.CompletedTask);
    }

    // A patient without referrals gets a heart consult and a heart operation, like the test patients
    [TestMethod]
    public async Task PatientWithoutReferrals_GetsTwoReferrals()
    {
        await CreateService(on: true).AddReferralsIfNeededAsync(UserId);

        CollectionAssert.AreEqual(new List<string> { "Z0001", "Z0008" }, _added.Select(r => r.CareCode).ToList());
        Assert.IsTrue(_added.All(r => r.PatientBSN == Bsn));
    }

    // When every referral already has an appointment, the patient gets new ones, so he can book again
    [TestMethod]
    public async Task EveryReferralHasAppointment_GetsNewReferrals()
    {
        _referrals.Setup(r => r.GetByPatientBsnAsync(Bsn)).ReturnsAsync(new List<Referral> { new() { ReferralId = 5, PatientBSN = Bsn } });
        _referrals.Setup(r => r.GetActiveAppointmentsAsync(Bsn)).ReturnsAsync(new List<Appointment> { new() { ReferralId = 5, PatientBSN = Bsn } });

        await CreateService(on: true).AddReferralsIfNeededAsync(UserId);

        Assert.AreEqual(2, _added.Count);
    }

    // A patient who still has a referral without an appointment gets nothing extra
    [TestMethod]
    public async Task PatientWithOpenReferral_GetsNothing()
    {
        _referrals.Setup(r => r.GetByPatientBsnAsync(Bsn)).ReturnsAsync(new List<Referral> { new() { ReferralId = 5, PatientBSN = Bsn } });

        await CreateService(on: true).AddReferralsIfNeededAsync(UserId);

        Assert.AreEqual(0, _added.Count);
    }

    // A user who is not a patient, like a specialist, gets no referrals
    [TestMethod]
    public async Task UserWithoutPatientProfile_GetsNothing()
    {
        _patients.Setup(p => p.GetByUserIdAsync(UserId)).ReturnsAsync((Patient?)null);

        await CreateService(on: true).AddReferralsIfNeededAsync(UserId);

        Assert.AreEqual(0, _added.Count);
    }

    // Without the setting (like on production) nobody gets test data
    [TestMethod]
    public async Task SettingOff_GetsNothing()
    {
        await CreateService(on: false).AddReferralsIfNeededAsync(UserId);

        Assert.AreEqual(0, _added.Count);
    }

    private TestReferralService CreateService(bool on) =>
        new(_patients.Object, _referrals.Object, TimeProvider.System,
            Options.Create(new TestDataOptions { ReferralsOnLogin = on }));
}