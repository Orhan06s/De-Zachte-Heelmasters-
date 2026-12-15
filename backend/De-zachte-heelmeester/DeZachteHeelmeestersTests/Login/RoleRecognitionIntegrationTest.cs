using System.Net;
using System.Net.Http.Json;

namespace DeZachteHeelmeestersTests.Login;

/// <summary>
/// LOG-05 Systeem herkent de rol na het inloggen.
/// Integration tests for test cases TC-LOG-11 to TC-LOG-15 from the test plan.
/// </summary>
[TestClass]
public class RoleRecognitionIntegrationTest
{
    private const string Password = "Test123!wachtwoord";
    private const string LoginUrl = "/api/auth/login";
    private const string SelectRoleUrl = "/api/auth/select-role";
    private const string CurrentUserUrl = "/api/auth/me";
    private const string PatientOnlyUrl = "/api/appointments/referrals";
    private const string SpecialistOnlyUrl = "/api/specialist/planning";

    // Text shown to the user, so it stays in Dutch.
    private const string NoRoleMessage = "Je account heeft nog geen rol. Neem contact op met de beheerder.";

    // AC1: a patient gets only the role patient, so the frontend shows the start page for patients
    [TestMethod]
    [TestProperty("LOG-05", "AC1")]
    public async Task TC_LOG_11_Patient_LogsInAsPatient()
    {
        var email = await TestEnvironment.CreateUserWithRolesAsync(Password, "Patient");
        using var client = TestEnvironment.CreateClient();

        var login = await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });
        var me = await GetCurrentUserAsync(client);

        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
        CollectionAssert.AreEqual(new List<string> { "Patient" }, (await login.Content.ReadFromJsonAsync<LoginResponse>())!.Roles);
        CollectionAssert.AreEqual(new List<string> { "Patient" }, me.Roles);
    }

    // AC2: a specialist logs in on the same login screen and gets the role specialist
    [TestMethod]
    [TestProperty("LOG-05", "AC2")]
    public async Task TC_LOG_12_Specialist_LogsInOnSameScreenAsSpecialist()
    {
        var email = await TestEnvironment.CreateUserWithRolesAsync(Password, "Specialist");
        using var client = TestEnvironment.CreateClient();

        var login = await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });
        var patientPage = await client.GetAsync(PatientOnlyUrl);

        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
        CollectionAssert.AreEqual(new List<string> { "Specialist" }, (await login.Content.ReadFromJsonAsync<LoginResponse>())!.Roles);
        Assert.AreEqual(HttpStatusCode.Forbidden, patientPage.StatusCode, "A specialist should not see the pages of a patient.");
    }

    // AC3: a specialist who is also a patient chooses as who he continues, and after that he only has that role
    [TestMethod]
    [TestProperty("LOG-05", "AC3")]
    public async Task TC_LOG_13_SpecialistAndPatient_ChoosesRoleAndOnlyHasThatRole()
    {
        var email = await TestEnvironment.CreateUserWithRolesAsync(Password, "Specialist", "Patient");
        using var client = TestEnvironment.CreateClient();

        var login = await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });
        Assert.AreEqual(2, (await login.Content.ReadFromJsonAsync<LoginResponse>())!.Roles.Count, "Both roles, so the frontend asks to choose.");

        // Before choosing he is logged in, but he can use the pages of neither role
        var meBeforeChoice = await GetCurrentUserAsync(client);
        Assert.AreEqual(0, meBeforeChoice.Roles.Count, "Before choosing he has no role yet.");
        CollectionAssert.AreEquivalent(new List<string> { "Specialist", "Patient" }, meBeforeChoice.AvailableRoles);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await client.GetAsync(SpecialistOnlyUrl)).StatusCode, "Before choosing no specialist pages.");
        Assert.AreEqual(HttpStatusCode.Forbidden, (await client.GetAsync(PatientOnlyUrl)).StatusCode, "Before choosing no patient pages.");

        var select = await client.PostAsJsonAsync(SelectRoleUrl, new { role = "Specialist" });
        var me = await GetCurrentUserAsync(client);
        var patientPage = await client.GetAsync(PatientOnlyUrl);

        Assert.AreEqual(HttpStatusCode.OK, select.StatusCode);
        CollectionAssert.AreEqual(new List<string> { "Specialist" }, me.Roles);
        CollectionAssert.AreEquivalent(new List<string> { "Specialist", "Patient" }, me.AvailableRoles);
        Assert.AreEqual(HttpStatusCode.Forbidden, patientPage.StatusCode, "After choosing specialist he should not see the pages of a patient.");
    }

    // AC4: an account without a role gets the message, is not logged in and stays on the login screen
    [TestMethod]
    [TestProperty("LOG-05", "AC4")]
    public async Task TC_LOG_14_AccountWithoutRole_MessageAndNotLoggedIn()
    {
        var email = await TestEnvironment.CreateUserWithRolesAsync(Password);
        using var client = TestEnvironment.CreateClient();

        var login = await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });
        var currentUser = await client.GetAsync(CurrentUserUrl);

        Assert.AreEqual(HttpStatusCode.Forbidden, login.StatusCode);
        Assert.AreEqual(NoRoleMessage, (await login.Content.ReadFromJsonAsync<ErrorResponse>())!.Message);
        Assert.AreEqual(HttpStatusCode.Unauthorized, currentUser.StatusCode, "The user should not be logged in.");
    }

    // AC3: a user cannot choose a role he does not have, and keeps his own role
    [TestMethod]
    [TestProperty("LOG-05", "AC3")]
    public async Task TC_LOG_15_ChooseRoleYouDoNotHave_IsRefused()
    {
        var email = await TestEnvironment.CreateUserWithRolesAsync(Password, "Patient");
        using var client = TestEnvironment.CreateClient();
        await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });

        var select = await client.PostAsJsonAsync(SelectRoleUrl, new { role = "Beheerder" });
        var me = await GetCurrentUserAsync(client);

        Assert.AreEqual(HttpStatusCode.BadRequest, select.StatusCode);
        CollectionAssert.AreEqual(new List<string> { "Patient" }, me.Roles);
    }

    private static async Task<CurrentUserResponse> GetCurrentUserAsync(HttpClient client)
    {
        var response = await client.GetAsync(CurrentUserUrl);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "The user should be logged in.");

        var body = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        Assert.IsNotNull(body);
        return body;
    }

    private sealed record LoginResponse(List<string> Roles);

    private sealed record CurrentUserResponse(string Email, List<string> Roles, List<string> AvailableRoles);

    private sealed record ErrorResponse(string Message);
}