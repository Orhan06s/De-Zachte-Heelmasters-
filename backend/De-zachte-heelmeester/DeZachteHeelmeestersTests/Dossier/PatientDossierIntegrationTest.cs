using System.Net;
using System.Net.Http.Json;
using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using DeZachteHeelmeestersTests.Appointments;
using Microsoft.Extensions.DependencyInjection;

namespace DeZachteHeelmeestersTests.Dossier;

/// <summary>
/// DOS-01 Patient sees his medical dossier.
/// Integration tests for AC1 (timeline), AC2 (attachments), AC3 (IDOR protection)
/// and the Definition of Done (only the role Patient has access).
/// </summary>
[TestClass]
public class PatientDossierIntegrationTest
{
    private const string DossierUrl = "/api/dossier";
    private const string ForbiddenMessage = "Je hebt geen toegang tot het medisch dossier van een andere patiënt.";
    private const string NoPatientMessage = "Bij dit account zijn geen patiëntgegevens gevonden.";

    [TestMethod]
    [TestProperty("DOS-01", "AC1")]
    public async Task OpenDossier_WithEvents_ReturnsTimelineInChronologicalOrderWithAuthorAndComments()
    {
        // Arrange
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();

        await SeedEventAsync(patient.Bsn, "Dr. Jansen", "Specialist", "Tweede consult: hartfilmpje normaal.",
            new DateTime(2026, 11, 15, 11, 0, 0),
            commentText: "Fijn om te horen!");

        await SeedEventAsync(patient.Bsn, "Dr. Bakker", "Huisarts", "Eerste opname: klachten vastgelegd.",
            new DateTime(2026, 11, 1, 9, 0, 0));

        // Act
        var response = await patient.Client.GetAsync(DossierUrl);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        var timeline = await response.Content.ReadFromJsonAsync<List<DossierEventResponse>>();
        Assert.IsNotNull(timeline);
        Assert.HasCount(2, timeline);

        Assert.AreEqual("Dr. Bakker", timeline[0].AuthorName, "Oldest event appears first.");
        Assert.AreEqual("Dr. Jansen", timeline[1].AuthorName);
        Assert.HasCount(1, timeline[1].Comments);
        Assert.AreEqual("Fijn om te horen!", timeline[1].Comments[0].Content);
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC2")]
    public async Task OpenAttachment_OwnPdfAttachment_ReturnsFileInline()
    {
        // Arrange
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 };
        var attachmentId = await SeedEventWithAttachmentAsync(
            patient.Bsn, "labuitslag.pdf", "application/pdf", pdfBytes);

        // Act
        var response = await patient.Client.GetAsync($"{DossierUrl}/attachments/{attachmentId}");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/pdf", response.Content.Headers.ContentType?.MediaType);
        CollectionAssert.AreEqual(pdfBytes, await response.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC3")]
    public async Task OpenDossier_OfOtherPatient_ReturnsForbiddenWithoutData()
    {
        // Arrange: patient A has a dossier event, patient B tries to open patient A's dossier
        using var patientA = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var patientB = await AppointmentTestHelpers.LoggedInPatientAsync();
        await SeedEventAsync(patientA.Bsn, "Dr. Jansen", "Specialist", "Vertrouwelijke diagnose van patiënt A.",
            new DateTime(2026, 11, 10, 10, 0, 0));

        // Act
        var response = await patientB.Client.GetAsync($"{DossierUrl}/{patientA.Bsn}");

        // Assert
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.AreEqual(ForbiddenMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));

        var rawBody = await response.Content.ReadAsStringAsync();
        Assert.IsFalse(rawBody.Contains("Vertrouwelijke diagnose"), "No data of the other patient may leak.");
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC3")]
    public async Task OpenAttachment_OfOtherPatient_ReturnsForbidden()
    {
        // Arrange: patient B tries to open an attachment belonging to patient A
        using var patientA = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var patientB = await AppointmentTestHelpers.LoggedInPatientAsync();
        var attachmentOfA = await SeedEventWithAttachmentAsync(
            patientA.Bsn, "scan.png", "image/png", new byte[] { 137, 80, 78, 71 });

        // Act
        var response = await patientB.Client.GetAsync($"{DossierUrl}/attachments/{attachmentOfA}");

        // Assert
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.AreEqual(ForbiddenMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }

    [TestMethod]
    [TestProperty("DOS-01", "DoD")]
    [DataRow("Huisarts")]
    [DataRow("Specialist")]
    [DataRow("Medewerker")]
    [DataRow("Beheerder")]
    public async Task OpenDossier_OtherRole_HasNoAccess(string role)
    {
        // Arrange: a logged-in user who does not have the Patient role
        using var client = await AppointmentTestHelpers.LoggedInClientAsync(role);

        // Act
        var response = await client.GetAsync(DossierUrl);

        // Assert
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    [TestProperty("DOS-01", "Extra")]
    public async Task OpenDossier_PatientWithoutPatientDetails_ReturnsNotFound()
    {
        // Arrange: user with role Patient, but no Patient record in the database
        using var client = await AppointmentTestHelpers.LoggedInClientAsync("Patient");

        // Act
        var response = await client.GetAsync(DossierUrl);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual(NoPatientMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }

    private static async Task SeedEventAsync(
        string patientBsn,
        string authorName,
        string authorRole,
        string content,
        DateTime createdAt,
        string? commentText = null)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var dossierEvent = new DossierEvent
        {
            PatientBSN = patientBsn,
            AuthorName = authorName,
            AuthorRole = authorRole,
            Content = content,
            CreatedAt = createdAt
        };

        if (commentText != null)
        {
            dossierEvent.Comments.Add(new DossierComment
            {
                AuthorName = "Test Patient",
                AuthorRole = "Patient",
                Content = commentText,
                CreatedAt = createdAt.AddHours(1)
            });
        }

        db.DossierEvents.Add(dossierEvent);
        await db.SaveChangesAsync();
    }

    private static async Task<int> SeedEventWithAttachmentAsync(
        string patientBsn,
        string fileName,
        string contentType,
        byte[] data)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var attachment = new DossierAttachment
        {
            FileName = fileName,
            ContentType = contentType,
            Data = data
        };

        var dossierEvent = new DossierEvent
        {
            PatientBSN = patientBsn,
            AuthorName = "Dr. Jansen",
            AuthorRole = "Specialist",
            Content = "Bijlage toegevoegd aan dossier.",
            CreatedAt = new DateTime(2026, 11, 12, 10, 0, 0),
            Attachments = new List<DossierAttachment> { attachment }
        };

        db.DossierEvents.Add(dossierEvent);
        await db.SaveChangesAsync();

        return attachment.AttachmentId;
    }
}