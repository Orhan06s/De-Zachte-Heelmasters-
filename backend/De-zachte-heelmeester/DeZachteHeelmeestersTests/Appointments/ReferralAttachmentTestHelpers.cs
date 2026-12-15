using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.Extensions.DependencyInjection;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// Shared setup for the tests where the patient sees the explanation and the attachment of a referral (VWZ-01 AC2).
/// The referral and the attachment are written straight to the test database, so these tests do not depend on the screen of the huisarts.
/// </summary>
public static class ReferralAttachmentTestHelpers
{
    private const string AttachmentsUrl = "/api/appointments/referrals/attachments";

    /// <summary>
    /// Creates a referral with an explanation and one attachment for the patient.
    /// Returns the ReferralId and the ReferralAttachmentId.
    /// </summary>
    public static async Task<(int ReferralId, int AttachmentId)> CreateReferralWithAttachmentAsync(
        TestPatient patient, string careCode, string explanation, string fileName, string contentType, byte[] data)
    {
        var referralId = await AppointmentTestHelpers.CreateReferralAsync(patient, careCode);

        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var referral = await db.Referrals.FindAsync(referralId);
        Assert.IsNotNull(referral);
        referral.Explanation = explanation;

        var attachment = new ReferralAttachment
        {
            ReferralId = referralId,
            FileName = fileName,
            ContentType = contentType,
            Size = data.Length,
            Data = data
        };
        db.ReferralAttachments.Add(attachment);
        await db.SaveChangesAsync();

        return (referralId, attachment.ReferralAttachmentId);
    }

    /// <summary>
    /// Asks one attachment of a referral and returns the response of the API.
    /// Takes a client, so a test can also try it with another role.
    /// </summary>
    public static Task<HttpResponseMessage> RequestAttachmentAsync(HttpClient client, int attachmentId) =>
        client.GetAsync($"{AttachmentsUrl}/{attachmentId}");
}
