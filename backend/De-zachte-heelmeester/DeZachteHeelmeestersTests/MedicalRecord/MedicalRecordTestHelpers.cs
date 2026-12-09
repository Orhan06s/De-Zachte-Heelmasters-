using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using DeZachteHeelmeestersTests.Appointments;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace DeZachteHeelmeestersTests.MedicalRecord;

/// <summary>
/// Shared setup for the medical record tests.
/// Events, reactions and attachments are written straight to the test database.
/// </summary>
public static class MedicalRecordTestHelpers
{
    private const string Password = "Test123!wachtwoord";
    private const string MedicalRecordUrl = "/api/medical-record";
    private const string AttachmentsUrl = "/api/medical-record/attachments";

    /// <summary>
    /// Creates a user with the given role that can place events and reactions.
    /// </summary>
    public static async Task<TestAuthor> CreateAuthorAsync(string role, string name)
    {
        var email = await TestEnvironment.CreateUserAsync(role, Password);

        using var scope = TestEnvironment.Api.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        var user = await userManager.FindByEmailAsync(email);
        Assert.IsNotNull(user);

        return new TestAuthor(user.Id, name, role);
    }

    /// <summary>
    /// Adds an event to the medical record of the patient and returns the MedicalRecordEntryId.
    /// </summary>
    public static async Task<int> AddEntryAsync(string patientBsn, TestAuthor author, DateTime createdAt, string text)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var entry = new MedicalRecordEntry
        {
            PatientBSN = patientBsn,
            AuthorUserId = author.UserId,
            AuthorName = author.Name,
            AuthorRole = author.Role,
            CreatedAt = createdAt,
            Text = text
        };
        db.MedicalRecordEntries.Add(entry);
        await db.SaveChangesAsync();

        return entry.MedicalRecordEntryId;
    }

    /// <summary>
    /// Adds a reaction to an event and returns the MedicalRecordCommentId.
    /// </summary>
    public static async Task<int> AddCommentAsync(int entryId, TestAuthor author, DateTime createdAt, string text)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var comment = new MedicalRecordComment
        {
            MedicalRecordEntryId = entryId,
            AuthorUserId = author.UserId,
            AuthorName = author.Name,
            AuthorRole = author.Role,
            CreatedAt = createdAt,
            Text = text
        };
        db.MedicalRecordComments.Add(comment);
        await db.SaveChangesAsync();

        return comment.MedicalRecordCommentId;
    }

    /// <summary>
    /// Adds an attachment to an event and returns the MedicalRecordAttachmentId.
    /// </summary>
    public static async Task<int> AddAttachmentAsync(int entryId, string fileName, string contentType, byte[] data)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var attachment = new MedicalRecordAttachment
        {
            MedicalRecordEntryId = entryId,
            FileName = fileName,
            ContentType = contentType,
            Data = data
        };
        db.MedicalRecordAttachments.Add(attachment);
        await db.SaveChangesAsync();

        return attachment.MedicalRecordAttachmentId;
    }

    /// <summary>
    /// Adds an attachment to a reaction and returns the MedicalRecordAttachmentId.
    /// </summary>
    public static async Task<int> AddCommentAttachmentAsync(int commentId, string fileName, string contentType, byte[] data)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var attachment = new MedicalRecordAttachment
        {
            MedicalRecordCommentId = commentId,
            FileName = fileName,
            ContentType = contentType,
            Data = data
        };
        db.MedicalRecordAttachments.Add(attachment);
        await db.SaveChangesAsync();

        return attachment.MedicalRecordAttachmentId;
    }

    /// <summary>
    /// Asks the medical record of the logged-in user and returns the response of the API.
    /// Takes a client, so a test can also try it with another role.
    /// </summary>
    public static Task<HttpResponseMessage> RequestMedicalRecordAsync(HttpClient client) =>
        client.GetAsync(MedicalRecordUrl);

    /// <summary>
    /// Gets the medical record of the logged-in patient.
    /// </summary>
    public static async Task<List<MedicalRecordEntryItem>> GetMedicalRecordAsync(TestPatient patient)
    {
        var response = await RequestMedicalRecordAsync(patient.Client);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Getting the medical record should succeed.");

        var record = await response.Content.ReadFromJsonAsync<List<MedicalRecordEntryItem>>();
        Assert.IsNotNull(record);

        return record;
    }

    /// <summary>
    /// Asks one attachment and returns the response of the API.
    /// </summary>
    public static Task<HttpResponseMessage> RequestAttachmentAsync(HttpClient client, int attachmentId) =>
        client.GetAsync($"{AttachmentsUrl}/{attachmentId}");
}
