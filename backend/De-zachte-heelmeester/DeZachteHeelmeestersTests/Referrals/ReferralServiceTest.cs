using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;
using Moq;

namespace DeZachteHeelmeestersTests.Referrals;

[TestClass]
public class ReferralServiceTest
{
    private const string PatientBsn = "123456782";
    private const string CareCode = "Z0021";
    private const string GeneralPractitionerUserId = "huisarts-1";

    private Mock<IReferralRepository> _mockReferralRepository = null!;
    private Mock<IPatientRepository> _mockPatientRepository = null!;
    private Mock<ICareTreatmentRepository> _mockCareTreatmentRepository = null!;
    private ReferralService _referralService = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockReferralRepository = new Mock<IReferralRepository>();
        _mockPatientRepository = new Mock<IPatientRepository>();
        _mockCareTreatmentRepository = new Mock<ICareTreatmentRepository>();

        // Standaard bestaan de patiënt en de zorgcode. Een test die iets anders wil, overschrijft dit.
        _mockPatientRepository.Setup(r => r.GetByBsnAsync(PatientBsn)).ReturnsAsync(new Patient { BSN = PatientBsn });
        _mockCareTreatmentRepository.Setup(r => r.ExistsAsync(CareCode)).ReturnsAsync(true);

        _referralService = new ReferralService(
            _mockReferralRepository.Object, _mockPatientRepository.Object, _mockCareTreatmentRepository.Object);
    }

    private static CreateReferralRequest ValidRequest() => new()
    {
        PatientBsn = PatientBsn,
        CareCode = CareCode,
        Explanation = "Hoofdpijn sinds twee weken, uitsluiten van afwijkingen.",
        Attachments = [new AttachmentUpload("foto.jpg", "image/jpeg", new byte[100])]
    };
    
    [TestMethod]
    [TestProperty("VWZ-01", "AC1")]
    public async Task TC_VWZ_01_CreateAsync_ValidRequest_SavesReferral()
    {
        // Arrange
        var request = ValidRequest();

        // Act
        var result = await _referralService.CreateAsync(request, GeneralPractitionerUserId);

        // Assert
        Assert.AreEqual(0, result.Count);
        _mockReferralRepository.Verify(r => r.AddAsync(It.IsAny<Referral>()), Times.Once);
    }

    [TestMethod]
    [TestProperty("VWZ-01", "AC1")]
    public async Task TC_VWZ_01_CreateAsync_NoExplanationAndNoAttachments_SavesReferral()
    {
        // Arrange
        var request = ValidRequest(); 
        request.Explanation = null;
        request.Attachments = [];
        
        // Act
        var result = await _referralService.CreateAsync(request, GeneralPractitionerUserId);
        
        // Assert
        Assert.AreEqual(0, result.Count);
        _mockReferralRepository.Verify(r => r.AddAsync(It.IsAny<Referral>()), Times.Once);
    }

    [TestMethod]
    [TestProperty("VWZ-01", "AC3")]
    public async Task TC_VWZ_03_CreateAsync_NoCareCode_ReturnsCareCodeErrorAndSavesNothing()
    {
        // Arrange
        var request = ValidRequest();
        request.CareCode = "";

        // Act
        var result = await _referralService.CreateAsync(request, GeneralPractitionerUserId);

        // Assert
        Assert.IsTrue(result.Any(e => e.Field == "careCode"));
        _mockReferralRepository.Verify(r => r.AddAsync(It.IsAny<Referral>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("VWZ-01", "Zorgcode")]
    public async Task TC_VWZ_03_CreateAsync_UnknownCareCode_ReturnsCareCodeError()
    {
        // Arrange
        var request = ValidRequest();
        request.CareCode = "Z9999";

        // Act
        var result = await _referralService.CreateAsync(request, GeneralPractitionerUserId);

        // Assert
        Assert.IsTrue(result.Any(e => e.Field == "careCode"));
        _mockReferralRepository.Verify(r => r.AddAsync(It.IsAny<Referral>()), Times.Never);
    }

    [TestMethod]
    [TestProperty("VWZ-02", "AC1")]
    public async Task TC_VWZ_04_CreateAsync_UnknownPatient_CreatesPatientWithoutAccount()
    {
        // Arrange
        var request = ValidRequest();
        request.PatientBsn = "111222333";

        // Act
        var result = await _referralService.CreateAsync(request, GeneralPractitionerUserId);

        // Assert
        Assert.HasCount(0, result);
        _mockPatientRepository.Verify(r => r.AddAsync(It.Is<Patient>(p => p.BSN == "111222333" && p.UserId == null)), Times.Once);
        _mockReferralRepository.Verify(r => r.AddAsync(It.IsAny<Referral>()), Times.Once);
    }

    [TestMethod]
    [TestProperty("VWZ-02", "AC3")]
    public async Task TC_VWZ_06_CreateAsync_InvalidBsn_ReturnsBsnErrorAndSavesNothing()
    {
        // Arrange
        var request = ValidRequest();
        request.PatientBsn = "123456789";

        // Act
        var result = await _referralService.CreateAsync(request, GeneralPractitionerUserId);

        // Assert
        Assert.IsTrue(result.Any(e => e.Field == "patientBsn" && e.Message == "Vul een geldig BSN in."));
        _mockPatientRepository.Verify(r => r.AddAsync(It.IsAny<Patient>()), Times.Never);
        _mockReferralRepository.Verify(r => r.AddAsync(It.IsAny<Referral>()), Times.Never);
    }

    [TestMethod]
    [TestProperty("VWZ-01", "Toelichting")]
    public async Task CreateAsync_ExplanationTooLong_ReturnsExplanationError()
    {
        // Arrange
        var request = ValidRequest();
        request.Explanation = new string('a', 2001);

        // Act
        var result = await _referralService.CreateAsync(request, GeneralPractitionerUserId);

        // Assert
        Assert.IsTrue(result.Any(e => e.Field == "explanation"));
        _mockReferralRepository.Verify(r => r.AddAsync(It.IsAny<Referral>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("VWZ-01", "Bijlagen")]
    public async Task TC_VWZ_02_CreateAsync_WrongFileType_ReturnsAttachmentsError()
    {
        // Arrange
        var request = ValidRequest();
        request.Attachments = [new AttachmentUpload("foutbestand.exe", "application/octet-stream", new byte[100])];

        // Act
        var result = await _referralService.CreateAsync(request, GeneralPractitionerUserId);

        // Assert
        Assert.IsTrue(result.Any(e => e.Field == "attachments"));
        _mockReferralRepository.Verify(r => r.AddAsync(It.IsAny<Referral>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("VWZ-01", "Zorgcode")]
    public async Task TC_VWZ_01_GetCareTreatmentsAsync_TwoCareTreatments_ReturnsBoth()
    {
        // Arrange
        _mockCareTreatmentRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(
        [
            new CareTreatment { CareCode = "Z0001", Description = "Consult hart", Specialization = "Cardiologie", DurationQuarters = 3 },
            new CareTreatment { CareCode = "Z0021", Description = "CT-scan hoofd", Specialization = "Radiologie", DurationQuarters = 2 }
        ]);

        // Act
        var result = await _referralService.GetCareTreatmentsAsync();

        // Assert
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("Z0001", result[0].CareCode);
        Assert.AreEqual("Consult hart", result[0].Description);
    }
}