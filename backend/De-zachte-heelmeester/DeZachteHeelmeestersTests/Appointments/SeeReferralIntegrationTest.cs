using System.Net;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// VWZ-01 AC2 Patient sees the referral: the care code, the explanation and the attachment.
/// Integration tests for TC-VWZ-02. The patient can also open the attachment, but only one of his own referrals.
/// </summary>
[TestClass]
public class SeeReferralIntegrationTest
{
    private const string NoAccessMessage = "Je hebt geen toegang tot deze bijlage.";
    private const string Explanation = "Pijn op de borst bij inspanning.";

    // Every pdf starts with these bytes (%PDF)
    private static readonly byte[] PdfFile = [0x25, 0x50, 0x44, 0x46];

    [TestMethod]
    [TestProperty("VWZ-01", "AC2")]
    public async Task TC_VWZ_02_OpenReferral_ShowsCareCodeExplanationAndAttachment()
    {
        // Arrange: the huisarts placed a referral with an explanation and a pdf
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var (referralId, attachmentId) = await ReferralAttachmentTestHelpers.CreateReferralWithAttachmentAsync(
            patient, "Z0001", Explanation, "Uitslag ECG.pdf", "application/pdf", PdfFile);

        // Act
        var referrals = await AppointmentTestHelpers.GetReferralsAsync(patient);

        // Assert: care code, explanation and the name of the attachment
        var referral = referrals.Single(r => r.ReferralId == referralId);
        Assert.AreEqual("Z0001", referral.CareCode);
        Assert.AreEqual(Explanation, referral.Explanation);
        Assert.IsNotNull(referral.Attachments);
        Assert.HasCount(1, referral.Attachments);
        Assert.AreEqual(attachmentId, referral.Attachments[0].ReferralAttachmentId);
        Assert.AreEqual("Uitslag ECG.pdf", referral.Attachments[0].FileName);
    }

    [TestMethod]
    [TestProperty("VWZ-01", "AC2")]
    public async Task TC_VWZ_02_OpenAttachment_GivesTheSameFile()
    {
        // Arrange: a referral of this patient with a pdf
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var (_, attachmentId) = await ReferralAttachmentTestHelpers.CreateReferralWithAttachmentAsync(
            patient, "Z0001", Explanation, "Uitslag ECG.pdf", "application/pdf", PdfFile);

        // Act
        var response = await ReferralAttachmentTestHelpers.RequestAttachmentAsync(patient.Client, attachmentId);

        // Assert: the same file with the same type
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "Opening the attachment should succeed.");
        Assert.AreEqual("application/pdf", response.Content.Headers.ContentType?.MediaType);
        CollectionAssert.AreEqual(PdfFile, await response.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    [TestProperty("VWZ-01", "AC2")]
    public async Task TC_VWZ_02_AttachmentOfOtherPatient_GivesNoAccessAndNoFile()
    {
        // Arrange: an attachment in a referral of another patient
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var otherPatient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var (_, otherAttachmentId) = await ReferralAttachmentTestHelpers.CreateReferralWithAttachmentAsync(
            otherPatient, "Z0001", Explanation, "Uitslag ECG.pdf", "application/pdf", PdfFile);

        // Act: the patient tries to open it with the id
        var response = await ReferralAttachmentTestHelpers.RequestAttachmentAsync(patient.Client, otherAttachmentId);

        // Assert: 403 Forbidden with a message instead of the file
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "No attachment of another patient.");
        Assert.AreEqual(NoAccessMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }

    [TestMethod]
    [TestProperty("VWZ-01", "AC2")]
    public async Task TC_VWZ_02_UnknownAttachment_GivesTheSameNoAccess()
    {
        // Arrange: a logged-in patient and an attachment id that does not exist
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();

        // Act
        var response = await ReferralAttachmentTestHelpers.RequestAttachmentAsync(patient.Client, int.MaxValue);

        // Assert: the same answer as for an attachment of another patient, so nobody can find out which ids exist
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "An unknown attachment gives the same answer as one of another patient.");
        Assert.AreEqual(NoAccessMessage, await AppointmentTestHelpers.ReadErrorMessageAsync(response));
    }

    [TestMethod]
    [TestProperty("VWZ-01", "DoD")]
    [DataRow("Huisarts")]
    [DataRow("Specialist")]
    [DataRow("Medewerker")]
    [DataRow("Beheerder")]
    public async Task TC_VWZ_02_OtherRole_CannotOpenAttachment(string role)
    {
        // Arrange: an existing attachment and a logged-in user who is not a patient
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var (_, attachmentId) = await ReferralAttachmentTestHelpers.CreateReferralWithAttachmentAsync(
            patient, "Z0001", Explanation, "Uitslag ECG.pdf", "application/pdf", PdfFile);
        using var client = await AppointmentTestHelpers.LoggedInClientAsync(role);

        // Act
        var response = await ReferralAttachmentTestHelpers.RequestAttachmentAsync(client, attachmentId);

        // Assert: this endpoint is only for a patient (403 Forbidden)
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "No attachment for another role.");
    }
}
