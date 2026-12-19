using System.Net;
using System.Net.Http.Json;
using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using DeZachteHeelmeestersTests.Appointments;
using DeZachteHeelmeestersTests.MedicalRecord;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace DeZachteHeelmeestersTests.PatientAccess;

[TestClass]
public class PatientAccessIntegrationTest
{
    private const string Url = "/api/patient/access";
    private static string Permission(string userId) => $"/api/specialist/access/{userId}";
    private static async Task<string> PatientId(TestPatient patient)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return (await db.Patients.FindAsync(patient.Bsn))!.UserId!;
    }
    private static async Task<PatientAccessResponse[]> List(HttpClient client) =>
        (await client.GetFromJsonAsync<PatientAccessResponse[]>(Url))!;

    [TestMethod]
    [TestProperty("TOE-01", "AC1")]
    [TestProperty("TestID", "TC-TOE-12")]
    public async Task Grant_AddsSpecialistAndAllowsAccess()
    {
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        Assert.AreEqual(HttpStatusCode.NoContent, (await patient.Client.PostAsync($"{Url}/{specialist.EmployeeId}", null)).StatusCode);
        Assert.AreEqual(specialist.EmployeeId, (await List(patient.Client)).Single().EmployeeId);
        Assert.AreEqual(HttpStatusCode.NoContent, (await specialist.Client.GetAsync(Permission(await PatientId(patient)))).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await specialist.Client.GetAsync(Permission(await PatientId(patient)) + "/record")).StatusCode);
    }

    [TestMethod]
    [TestProperty("TOE-01", "AC2")]
    [TestProperty("TestID", "TC-TOE-13")]
    public async Task Revoke_RemovesSpecialistAndDeniesAccess()
    {
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        var author = await MedicalRecordTestHelpers.CreateAuthorAsync("Huisarts", "Test Huisarts");
        var entryId = await MedicalRecordTestHelpers.AddEntryAsync(patient.Bsn, author, DateTime.UtcNow, "Testuitslag");
        byte[] data = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n%%EOF");
        var attachmentId = await MedicalRecordTestHelpers.AddAttachmentAsync(entryId, "Uitslag.pdf", "application/pdf", data);
        var attachmentUrl = Permission(await PatientId(patient)) + $"/record/attachments/{attachmentId}";
        var url = $"{Url}/{specialist.EmployeeId}";
        Assert.AreEqual(HttpStatusCode.NoContent, (await patient.Client.PostAsync(url, null)).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await specialist.Client.GetAsync(Permission(await PatientId(patient)))).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await specialist.Client.GetAsync(Permission(await PatientId(patient)) + "/record")).StatusCode);
        using var attachment = await specialist.Client.GetAsync(attachmentUrl);
        Assert.AreEqual(HttpStatusCode.OK, attachment.StatusCode);
        CollectionAssert.AreEqual(data, await attachment.Content.ReadAsByteArrayAsync());
        Assert.AreEqual(HttpStatusCode.NoContent, (await patient.Client.DeleteAsync(url)).StatusCode);
        Assert.AreEqual(0, (await List(patient.Client)).Length);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await specialist.Client.GetAsync(Permission(await PatientId(patient)))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await specialist.Client.GetAsync(Permission(await PatientId(patient)) + "/record")).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await specialist.Client.GetAsync(attachmentUrl)).StatusCode);
    }

    [TestMethod]
    [TestProperty("TOE-01", "AC3")]
    [TestProperty("TestID", "TC-TOE-03")]
    public async Task Grant_EmployeeWithoutSpecialistRole_IsRejected()
    {
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        var email = await TestEnvironment.CreateUserAsync("Patient", "Test123!wachtwoord");
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = (await manager.FindByEmailAsync(email))!;
        var employee = new Employee { UserId = user.Id, Name = "Test", Specialization = "Test" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        Assert.AreEqual(HttpStatusCode.BadRequest, (await patient.Client.PostAsync($"{Url}/{employee.EmployeeId}", null)).StatusCode);
        Assert.AreEqual(0, (await List(patient.Client)).Length);
    }

    [TestMethod]
    public async Task Specialist_CannotManagePermissions()
    {
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        var url = $"{Url}/{specialist.EmployeeId}";
        Assert.AreEqual(HttpStatusCode.Forbidden, (await specialist.Client.GetAsync(Url)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await specialist.Client.PostAsync(url, null)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await specialist.Client.DeleteAsync(url)).StatusCode);
    }

    [TestMethod]
    public async Task DuplicateGrant_AndRepeatedRevoke_AreIdempotent()
    {
        using var patient = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        var url = $"{Url}/{specialist.EmployeeId}";
        for (var i = 0; i < 2; i++)
            Assert.AreEqual(HttpStatusCode.NoContent, (await patient.Client.PostAsync(url, null)).StatusCode);
        Assert.AreEqual(1, (await List(patient.Client)).Length);
        for (var i = 0; i < 2; i++)
            Assert.AreEqual(HttpStatusCode.NoContent, (await patient.Client.DeleteAsync(url)).StatusCode);
        Assert.AreEqual(0, (await List(patient.Client)).Length);
    }

    [TestMethod]
    public async Task Anonymous_CannotUseEndpoints()
    {
        using var client = TestEnvironment.CreateClient();
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.GetAsync(Url)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.PostAsync($"{Url}/1", null)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"{Url}/1")).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.GetAsync(Permission("unknown"))).StatusCode);
    }

    [TestMethod]
    public async Task Permission_IsIsolatedByPatientAndSpecialist()
    {
        using var first = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var second = await AppointmentTestHelpers.LoggedInPatientAsync();
        using var specialist = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        using var other = await AppointmentTestHelpers.LoggedInSpecialistAsync();
        var firstPermission = Permission(await PatientId(first));
        Assert.AreEqual(HttpStatusCode.Forbidden, (await specialist.Client.GetAsync(firstPermission)).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await first.Client.PostAsync($"{Url}/{specialist.EmployeeId}", null)).StatusCode);
        Assert.AreEqual(0, (await List(second.Client)).Length);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await specialist.Client.GetAsync(Permission(await PatientId(second)))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await other.Client.GetAsync(firstPermission)).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await second.Client.DeleteAsync($"{Url}/{specialist.EmployeeId}")).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await specialist.Client.GetAsync(firstPermission)).StatusCode);
    }
}
