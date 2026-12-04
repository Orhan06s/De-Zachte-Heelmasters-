using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;
using Moq;

namespace DeZachteHeelmeestersTests.Dossier;

[TestClass]
public class DossierServiceTest
{
    private const string UserId = "user-1";
    private const string Bsn = "111222333";
    private const string OtherBsn = "999888777";

    private Mock<IPatientRepository> _mockPatientRepository = null!;
    private Mock<IDossierRepository> _mockDossierRepository = null!;
    private DossierService _dossierService = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockPatientRepository = new Mock<IPatientRepository>();
        _mockDossierRepository = new Mock<IDossierRepository>();

        // The logged-in user is the patient with this BSN
        _mockPatientRepository.Setup(r => r.GetByUserIdAsync(UserId))
            .ReturnsAsync(new Patient { BSN = Bsn, UserId = UserId });

        _dossierService = new DossierService(
            _mockPatientRepository.Object,
            _mockDossierRepository.Object);
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC1")]
    public async Task GetTimelineAsync_OwnDossier_ReturnsEventsInChronologicalOrderWithAuthorAndComments()
    {
        // Arrange: events returned out of order to verify chronological sorting
        var laterEvent = new DossierEvent
        {
            EventId = 2,
            PatientBSN = Bsn,
            AuthorName = "Dr. Jansen",
            AuthorRole = "Specialist",
            Content = "Bloeduitslag besproken, waarden zijn goed.",
            CreatedAt = new DateTime(2026, 11, 10, 14, 0, 0),
            Comments = new List<DossierComment>
            {
                new()
                {
                    CommentId = 20,
                    EventId = 2,
                    AuthorName = "Test Patient",
                    AuthorRole = "Patient",
                    Content = "Bedankt voor de uitleg!",
                    CreatedAt = new DateTime(2026, 11, 10, 16, 0, 0)
                },
                new()
                {
                    CommentId = 19,
                    EventId = 2,
                    AuthorName = "Dr. Jansen",
                    AuthorRole = "Specialist",
                    Content = "Laat het weten als je vragen hebt.",
                    CreatedAt = new DateTime(2026, 11, 10, 14, 30, 0)
                }
            }
        };

        var earlierEvent = new DossierEvent
        {
            EventId = 1,
            PatientBSN = Bsn,
            AuthorName = "Dr. Bakker",
            AuthorRole = "Huisarts",
            Content = "Doorverwijzing naar cardiologie.",
            CreatedAt = new DateTime(2026, 11, 1, 9, 30, 0)
        };

        _mockDossierRepository.Setup(r => r.GetEventsByPatientBsnAsync(Bsn))
            .ReturnsAsync(new List<DossierEvent> { laterEvent, earlierEvent });

        // Act
        var result = await _dossierService.GetTimelineAsync(UserId);

        // Assert
        Assert.AreEqual(DossierAccessStatus.Allowed, result.Status);
        Assert.HasCount(2, result.Events);
        Assert.AreEqual(1, result.Events[0].EventId, "Oldest event comes first.");
        Assert.AreEqual("Dr. Bakker", result.Events[0].AuthorName);
        Assert.AreEqual(2, result.Events[1].EventId);
        Assert.HasCount(2, result.Events[1].Comments);
        Assert.AreEqual(19, result.Events[1].Comments[0].CommentId, "Comments are also in chronological order.");
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC2")]
    public async Task GetAttachmentAsync_OwnAttachment_ReturnsFileData()
    {
        // Arrange
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var attachment = new DossierAttachment
        {
            AttachmentId = 5,
            EventId = 1,
            FileName = "uitslag.pdf",
            ContentType = "application/pdf",
            Data = pdfBytes,
            DossierEvent = new DossierEvent { EventId = 1, PatientBSN = Bsn }
        };

        _mockDossierRepository.Setup(r => r.GetAttachmentByIdAsync(5))
            .ReturnsAsync(attachment);

        // Act
        var result = await _dossierService.GetAttachmentAsync(UserId, 5);

        // Assert
        Assert.AreEqual(DossierAccessStatus.Allowed, result.Status);
        Assert.AreEqual("uitslag.pdf", result.FileName);
        Assert.AreEqual("application/pdf", result.ContentType);
        CollectionAssert.AreEqual(pdfBytes, result.Data);
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC3")]
    public async Task GetTimelineAsync_OtherPatientBsn_ReturnsForbiddenAndNoEvents()
    {
        // Act
        var result = await _dossierService.GetTimelineAsync(UserId, OtherBsn);

        // Assert
        Assert.AreEqual(DossierAccessStatus.Forbidden, result.Status);
        Assert.IsEmpty(result.Events);
        _mockDossierRepository.Verify(r => r.GetEventsByPatientBsnAsync(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC3")]
    public async Task GetAttachmentAsync_AttachmentOfOtherPatient_ReturnsForbiddenAndNoData()
    {
        // Arrange: the attachment exists, but belongs to another patient
        var attachment = new DossierAttachment
        {
            AttachmentId = 9,
            EventId = 2,
            FileName = "geheim.pdf",
            ContentType = "application/pdf",
            Data = new byte[] { 1, 2, 3 },
            DossierEvent = new DossierEvent { EventId = 2, PatientBSN = OtherBsn }
        };

        _mockDossierRepository.Setup(r => r.GetAttachmentByIdAsync(9))
            .ReturnsAsync(attachment);

        // Act
        var result = await _dossierService.GetAttachmentAsync(UserId, 9);

        // Assert
        Assert.AreEqual(DossierAccessStatus.Forbidden, result.Status);
        Assert.IsNull(result.Data);
        Assert.IsNull(result.FileName);
    }

    [TestMethod]
    [TestProperty("DOS-01", "Extra")]
    public async Task GetTimelineAsync_UserWithoutPatientDetails_ReturnsPatientNotFound()
    {
        // Arrange
        _mockPatientRepository.Setup(r => r.GetByUserIdAsync("unknown-user"))
            .ReturnsAsync((Patient?)null);

        // Act
        var result = await _dossierService.GetTimelineAsync("unknown-user");

        // Assert
        Assert.AreEqual(DossierAccessStatus.PatientNotFound, result.Status);
        Assert.IsEmpty(result.Events);
    }
}