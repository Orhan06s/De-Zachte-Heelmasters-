using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using De_zachte_heelmeester;
using De_zachte_heelmeester.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DeZachteHeelmeestersTests.Login;

/// <summary>
/// LOG-04 Inloggen met verificatiemail.
/// Integration tests with the setting RequireEmailVerification turned on.
/// </summary>
[TestClass]
public class LoginVerificationIntegrationTest
{
    private const string Password = "Test123!wachtwoord";
    private const string LoginUrl = "/api/auth/login";
    private const string VerifyUrl = "/api/auth/verify-code";
    private const string CurrentUserUrl = "/api/auth/me";

    private static WebApplicationFactory<Program> _api = null!;

    [ClassInitialize]
    public static void Start(TestContext _)
    {
        // Same API as the other tests, but with email verification turned on
        _api = TestEnvironment.Api.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Login:RequireEmailVerification"] = "true",
                    ["Smtp:Host"] = ""
                })));
    }

    [ClassCleanup]
    public static void Stop() => _api.Dispose();

    // AC1: correct password, the user types the code within 5 minutes and is logged in
    [TestMethod]
    [TestProperty("LOG-04", "AC1")]
    public async Task TC_LOG_09_CodeWithinFiveMinutes_LogsIn()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", Password);
        using var client = CreateClient();

        var login = await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });
        var beforeCode = await client.GetAsync(CurrentUserUrl);

        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, beforeCode.StatusCode, "Without the code the user is not logged in yet.");

        var code = await GetCodeFromEmailAsync(email);
        var verify = await client.PostAsJsonAsync(VerifyUrl, new { email, code });
        var afterCode = await client.GetAsync(CurrentUserUrl);

        Assert.AreEqual(HttpStatusCode.OK, verify.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, afterCode.StatusCode);
    }

    // A wrong code gives a message and does not log in
    [TestMethod]
    [TestProperty("LOG-04", "AC1")]
    public async Task WrongCode_ShowsMessageAndNotLoggedIn()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", Password);
        using var client = CreateClient();
        await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });
        var code = await GetCodeFromEmailAsync(email);
        var wrongCode = code == "000000" ? "111111" : "000000";

        var verify = await client.PostAsJsonAsync(VerifyUrl, new { email, code = wrongCode });
        var currentUser = await client.GetAsync(CurrentUserUrl);

        Assert.AreEqual(HttpStatusCode.BadRequest, verify.StatusCode);
        StringAssert.Contains(await verify.Content.ReadAsStringAsync(), "klopt niet");
        Assert.AreEqual(HttpStatusCode.Unauthorized, currentUser.StatusCode);
    }

    // AC2: the code is older than 5 minutes, the user gets a message and is not logged in
    [TestMethod]
    [TestProperty("LOG-04", "AC2")]
    public async Task ExpiredCode_ShowsMessageAndNotLoggedIn()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", Password);
        using var client = CreateClient();
        await client.PostAsJsonAsync(LoginUrl, new { email, password = Password });
        var code = await GetCodeFromEmailAsync(email);
        await MakeCodesExpiredAsync(email);

        var verify = await client.PostAsJsonAsync(VerifyUrl, new { email, code });
        var currentUser = await client.GetAsync(CurrentUserUrl);

        Assert.AreEqual(HttpStatusCode.BadRequest, verify.StatusCode);
        StringAssert.Contains(await verify.Content.ReadAsStringAsync(), "verlopen");
        Assert.AreEqual(HttpStatusCode.Unauthorized, currentUser.StatusCode);
    }

    // A code works only once, also when it is sent twice at the same time
    [TestMethod]
    [TestProperty("LOG-04", "AC1")]
    public async Task SameCodeTwiceAtOnce_OnlyOneLogin()
    {
        // Try it 10 times, because two requests are not always exactly at the same time
        for (var i = 0; i < 10; i++)
        {
            var email = await TestEnvironment.CreateUserAsync("Patient", Password);
            using var loginClient = CreateClient();
            await loginClient.PostAsJsonAsync(LoginUrl, new { email, password = Password });
            var code = await GetCodeFromEmailAsync(email);

            using var clientA = CreateClient();
            using var clientB = CreateClient();
            var responses = await Task.WhenAll(
                clientA.PostAsJsonAsync(VerifyUrl, new { email, code }),
                clientB.PostAsJsonAsync(VerifyUrl, new { email, code }));

            Assert.AreEqual(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK), "Only one of the two may log in.");
        }
    }

    private static HttpClient CreateClient() =>
        _api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task<string> GetCodeFromEmailAsync(string email)
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var message = await db.EmailMessages
            .Where(m => m.To == email)
            .OrderByDescending(m => m.EmailMessageId)
            .FirstAsync();

        return Regex.Match(message.Body, @"\b(\d{6})\b").Groups[1].Value;
    }

    private static async Task MakeCodesExpiredAsync(string email)
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.LoginCodes
            .Where(c => c.User.Email == email)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ExpiresAt, DateTime.UtcNow.AddMinutes(-1)));
    }
}