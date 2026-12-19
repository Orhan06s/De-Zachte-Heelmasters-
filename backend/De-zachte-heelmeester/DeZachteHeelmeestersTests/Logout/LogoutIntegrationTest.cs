using System.Net;
using System.Net.Http.Json;

namespace DeZachteHeelmeestersTests.Logout;

/// <summary>
/// The user logs out with the button in the navigation.
/// </summary>
[TestClass]
public class LogoutIntegrationTest
{
    private const string Password = "Test123!wachtwoord";
    private const string LoginUrl = "/api/auth/login";
    private const string LogoutUrl = "/api/auth/logout";
    private const string CurrentUserUrl = "/api/auth/me";

    // A logged-in user logs out. After that he is no longer logged in.
    [TestMethod]
    [TestProperty("LOG-02", "Uitloggen")]
    public async Task Logout_LoggedInUser_IsLoggedOut()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", Password);
        using var client = TestEnvironment.CreateClient();
        var login = await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });
        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode, "Logging in must succeed first.");

        var logout = await client.PostAsync(LogoutUrl, null);
        var currentUser = await client.GetAsync(CurrentUserUrl);

        Assert.AreEqual(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, currentUser.StatusCode);
    }
}