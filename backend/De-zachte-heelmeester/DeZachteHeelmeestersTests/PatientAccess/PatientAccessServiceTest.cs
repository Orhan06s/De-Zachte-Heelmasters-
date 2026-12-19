using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;
using Moq;

namespace DeZachteHeelmeestersTests.PatientAccess;

[TestClass]
public class PatientAccessServiceTest
{
    private readonly Mock<IPatientRepository> patients = new();
    private readonly Mock<IPatientAccessRepository> access = new();
    private PatientAccessService Service => new(patients.Object, access.Object);

    [TestMethod]
    public async Task Grant_UnknownPatient_DoesNotWrite()
    {
        patients.Setup(p => p.GetByUserIdAsync("missing")).ReturnsAsync((Patient?)null);
        Assert.AreEqual(AccessResult.PatientNotFound, await Service.GrantAsync("missing", 1));
        access.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Grant_UnknownSpecialist_DoesNotWrite()
    {
        patients.Setup(p => p.GetByUserIdAsync("patient")).ReturnsAsync(new Patient { BSN = "test" });
        access.Setup(a => a.IsSpecialistAsync(1)).ReturnsAsync(false);
        Assert.AreEqual(AccessResult.InvalidSpecialist, await Service.GrantAsync("patient", 1));
        access.Verify(a => a.GrantAsync(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }

    [TestMethod]
    public async Task Grant_ValidSpecialist_UsesAuthenticatedPatient()
    {
        patients.Setup(p => p.GetByUserIdAsync("patient")).ReturnsAsync(new Patient { BSN = "test" });
        access.Setup(a => a.IsSpecialistAsync(1)).ReturnsAsync(true);
        Assert.AreEqual(AccessResult.Success, await Service.GrantAsync("patient", 1));
        access.Verify(a => a.GrantAsync("test", 1), Times.Once);
    }

    [TestMethod]
    public async Task Revoke_ValidPatient_UsesAuthenticatedPatient()
    {
        patients.Setup(p => p.GetByUserIdAsync("patient")).ReturnsAsync(new Patient { BSN = "test" });
        Assert.AreEqual(AccessResult.Success, await Service.RevokeAsync("patient", 1));
        access.Verify(a => a.RevokeAsync("test", 1), Times.Once);
    }

    [TestMethod]
    public async Task Permission_UnknownPatient_IsDenied()
    {
        patients.Setup(p => p.GetByUserIdAsync("missing")).ReturnsAsync((Patient?)null);
        Assert.IsFalse(await Service.CanAccessAsync("specialist", "missing"));
        access.VerifyNoOtherCalls();
    }
}
