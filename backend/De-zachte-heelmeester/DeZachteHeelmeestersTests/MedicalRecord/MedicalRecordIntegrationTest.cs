using DeZachteHeelmeestersTests.Appointments;
using System.Net;

namespace DeZachteHeelmeestersTests.MedicalRecord;

/// <summary>
/// DOS-01 Patient sees his medical record.
/// Integration tests for TC-DOS-01 (AC1), TC-DOS-02 (AC2), TC-DOS-03 (AC3), TC-DOS-11 (only the role Patient has access) and TC-DOS-12 (an account with the role Patient but without patient details gets a message).
/// </summary>
[TestClass]
public class MedicalRecordIntegrationTest
{
    private const string NoAccessMessage = "Je hebt geen toegang tot dit dossier.";
    private const string NoPatientMessage = "Bij dit account zijn geen gegevens van een patiënt gevonden.";

    // Every pdf starts with these bytes (%PDF)
    private static readonly byte[] PdfFile = [0x25, 0x50, 0x44, 0x46];

    [TestMethod]
    [TestProperty("DOS-01", "AC1")]
    public async Task TC_DOS_01_OpenRecord_ShowsEventsNewestFirstWithAuthorAndComments()
    {
        // Arrange: three events, saved in a mixed order, and two reactions on the newest event
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var gp = await MedicalRecordTestHelpers.CreateAuthorAsync("Huisarts", "Amber de Geel");
        var specialist = await MedicalRecordTestHelpers.CreateAuthorAsync("Specialist", "Andrea de Jong");
        var now = DateTime.UtcNow;

        await MedicalRecordTestHelpers.AddEntryAsync(patient.Bsn, gp, now.AddDays(-14), "Oudste bericht");
        var newestId = await MedicalRecordTestHelpers.AddEntryAsync(patient.Bsn, specialist, now.AddDays(-1), "Nieuwste bericht");
        await MedicalRecordTestHelpers.AddEntryAsync(patient.Bsn, specialist, now.AddDays(-7), "Middelste bericht");

        await MedicalRecordTestHelpers.AddCommentAsync(newestId, specialist, now.AddHours(-2), "Tweede reactie");
        await MedicalRecordTestHelpers.AddCommentAsync(newestId, gp, now.AddHours(-3), "Eerste reactie");

        // Act
        var record = await MedicalRecordTestHelpers.GetMedicalRecordAsync(patient);

        // Assert: newest event first, with who placed it, and the reactions from old to new
        CollectionAssert.AreEqual(
            new[] { "Nieuwste bericht", "Middelste bericht", "Oudste bericht" },
            record.Select(e => e.Text).ToArray());

        Assert.AreEqual("Andrea de Jong", record[0].AuthorName);
        Assert.AreEqual("Specialist", record[0].AuthorRole);
        Assert.AreEqual("Amber de Geel", record[2].AuthorName);
        Assert.AreEqual("Huisarts", record[2].AuthorRole);

        CollectionAssert.AreEqual(
            new[] { "Eerste reactie", "Tweede reactie" },
            record[0].Comments.Select(c => c.Text).ToArray());
        Assert.AreEqual("Amber de Geel", record[0].Comments[0].AuthorName);
        Assert.IsEmpty(record[1].Comments);

        // The times come as UTC (with a Z), so the screen can show Dutch time
        Assert.AreEqual(DateTimeKind.Utc, record[0].CreatedAt.Kind);
        Assert.AreEqual(DateTimeKind.Utc, record[0].Comments[0].CreatedAt.Kind);
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC2")]
    public async Task TC_DOS_02_OpenAttachment_GivesTheSameFile()
    {
        // Arrange: an event with a pdf
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var gp = await MedicalRecordTestHelpers.CreateAuthorAsync("Huisarts", "Amber de Geel");
        var entryId = await MedicalRecordTestHelpers.AddEntryAsync(patient.Bsn, gp, DateTime.UtcNow, "Uitslag van het onderzoek");
        var attachmentId = await MedicalRecordTestHelpers.AddAttachmentAsync(entryId, "Uitslag.pdf", "application/pdf", PdfFile);

        // Act: the timeline shows the attachment, then the patient opens it
        var record = await MedicalRecordTestHelpers.GetMedicalRecordAsync(patient);
        var response = await MedicalRecordTestHelpers.RequestAttachmentAsync(patient.Client, attachmentId);

        // Assert: name and type in the timeline, and the same file when it is opened
        Assert.HasCount(1, record[0].Attachments);
        Assert.AreEqual(attachmentId, record[0].Attachments[0].Id);
        Assert.AreEqual("Uitslag.pdf", record[0].Attachments[0].FileName);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Opening the attachment should succeed.");
        Assert.AreEqual("application/pdf", response.Content.Headers.ContentType?.MediaType);
        CollectionAssert.AreEqual(PdfFile, await response.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC3")]
    public async Task TC_DOS_03_EventOfOtherPatient_IsNotInRecord()
    {
        // Arrange: one event for this patient, one newer event for another patient
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var otherPatient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var gp = await MedicalRecordTestHelpers.CreateAuthorAsync("Huisarts", "Amber de Geel");

        await MedicalRecordTestHelpers.AddEntryAsync(patient.Bsn, gp, DateTime.UtcNow.AddDays(-1), "Eigen bericht");
        await MedicalRecordTestHelpers.AddEntryAsync(otherPatient.Bsn, gp, DateTime.UtcNow, "Bericht van een ander");

        // Act
        var record = await MedicalRecordTestHelpers.GetMedicalRecordAsync(patient);

        // Assert: only his own event
        Assert.HasCount(1, record);
        Assert.AreEqual("Eigen bericht", record[0].Text);
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC3")]
    public async Task TC_DOS_03_AttachmentOfOtherPatient_GivesNoAccessAndNoFile()
    {
        // Arrange: an attachment in the record of another patient
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var otherPatient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var gp = await MedicalRecordTestHelpers.CreateAuthorAsync("Huisarts", "Amber de Geel");

        var otherEntryId = await MedicalRecordTestHelpers.AddEntryAsync(otherPatient.Bsn, gp, DateTime.UtcNow, "Bericht van een ander");
        var otherAttachmentId = await MedicalRecordTestHelpers.AddAttachmentAsync(otherEntryId, "Uitslag.pdf", "application/pdf", PdfFile);

        // Act: the patient tries to open it with the id
        var response = await MedicalRecordTestHelpers.RequestAttachmentAsync(patient.Client, otherAttachmentId);

        // Assert: 403 Forbidden with a message instead of the file
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "No attachment of another patient.");
        Assert.AreEqual(NoAccessMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }

    [TestMethod]
    [TestProperty("DOS-01", "DoD")]
    [DataRow("Huisarts")]
    [DataRow("Specialist")]
    [DataRow("Medewerker")]
    [DataRow("Beheerder")]
    public async Task TC_DOS_11_OtherRole_HasNoAccessToPatientRecord(string role)
    {
        // Arrange: a logged-in user who is not a patient
        using var client = await AppointmentTestHelpers.LoggedInClientAsync(role);

        // Act
        var response = await MedicalRecordTestHelpers.RequestMedicalRecordAsync(client);

        // Assert: this endpoint is only for a patient and his own record (403 Forbidden)
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "No medical record for another role.");
    }

    [TestMethod]
    [TestProperty("DOS-01", "Extra")]
    public async Task TC_DOS_12_PatientWithoutPatientDetails_GetsNotFound()
    {
        // Arrange: a user with the role Patient, but without patient details
        using var client = await AppointmentTestHelpers.LoggedInClientAsync("Patient");

        // Act
        var response = await MedicalRecordTestHelpers.RequestMedicalRecordAsync(client);

        // Assert: 404 with a message, not an empty record that looks like a new patient
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode, "No medical record without patient details.");
        Assert.AreEqual(NoPatientMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }

    [TestMethod]
    [TestProperty("DOS-01", "AC2")]
    public async Task TC_DOS_13_AttachmentOfComment_IsShownAndOpens()
    {
        // Arrange: a reaction with a pdf on an event of this patient
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var gp = await MedicalRecordTestHelpers.CreateAuthorAsync("Huisarts", "Amber de Geel");
        var entryId = await MedicalRecordTestHelpers.AddEntryAsync(patient.Bsn, gp, DateTime.UtcNow.AddHours(-1), "Verwijzing naar de cardioloog");
        var commentId = await MedicalRecordTestHelpers.AddCommentAsync(entryId, gp, DateTime.UtcNow, "Uitslag erbij gezet");
        var attachmentId = await MedicalRecordTestHelpers.AddCommentAttachmentAsync(commentId, "Uitslag.pdf", "application/pdf", PdfFile);

        // Act: the timeline shows the attachment, then the patient opens it
        var record = await MedicalRecordTestHelpers.GetMedicalRecordAsync(patient);
        var response = await MedicalRecordTestHelpers.RequestAttachmentAsync(patient.Client, attachmentId);

        // Assert: the attachment is with the reaction, not with the event, and gives the same file
        Assert.IsEmpty(record[0].Attachments);
        Assert.HasCount(1, record[0].Comments[0].Attachments);
        Assert.AreEqual(attachmentId, record[0].Comments[0].Attachments[0].Id);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Opening the attachment of a reaction should succeed.");
        CollectionAssert.AreEqual(PdfFile, await response.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    [TestProperty("DOS-01", "Extra")]
    public async Task TC_DOS_14_UnknownAttachment_GivesTheSameNoAccess()
    {
        // Arrange: a logged-in patient and an attachment id that does not exist
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();

        // Act
        var response = await MedicalRecordTestHelpers.RequestAttachmentAsync(patient.Client, int.MaxValue);

        // Assert: the same answer as for an attachment of another patient, so nobody can find out which ids exist
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "An unknown attachment gives the same answer as one of another patient.");
        Assert.AreEqual(NoAccessMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }
}
