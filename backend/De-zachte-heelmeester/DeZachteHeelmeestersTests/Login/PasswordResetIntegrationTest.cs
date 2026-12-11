using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using De_zachte_heelmeester.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeZachteHeelmeestersTests.Login;

/// <summary>
/// LOG-05: A user can request a password-reset link and set a new password.
/// These tests describe the HTTP contract expected from the password-reset feature.
/// </summary>
[TestClass]
public class PasswordResetIntegrationTest
{
    private const string ForgotPasswordUrl = "/api/auth/forgot-password";
    private const string ResetPasswordUrl = "/api/auth/reset-password";
    private const string LoginUrl = "/api/auth/login";
    private const string OriginalPassword = "Test123!";
    private const string NewPassword = "Nieuw123!";

    /// <summary>
    /// AC1: A known account receives an email containing a link with a user ID and reset token.
    /// The test environment stores outgoing email in EmailMessages instead of sending it.
    /// </summary>
    [TestMethod]
    [TestProperty("LOG-03", "AC1")]
    public async Task TC_LOG_18_ExistingUserRequestsReset_StoresEmailWithResetLink()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", OriginalPassword);
        using var client = TestEnvironment.CreateClient();

        var response = await client.PostAsJsonAsync(ForgotPasswordUrl, new { email });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        var message = await FindLatestEmailAsync(email);
        Assert.IsNotNull(message, "A reset email should be stored for the account.");
        StringAssert.Contains(message.Body, "userId=");
        StringAssert.Contains(message.Body, "token=");
        StringAssert.Contains(message.Subject.ToLowerInvariant(), "wachtwoord");
    }

    /// <summary>
    /// Security: an unknown email address must not reveal whether an account exists.
    /// </summary>
    [TestMethod]
    [TestProperty("LOG-03", "AC1")]
    public async Task TC_LOG_19_UnknownEmailRequestsReset_ReturnsSameGenericResponseWithoutEmail()
    {
        var existingEmail = await TestEnvironment.CreateUserAsync("Patient", OriginalPassword);
        var unknownEmail = $"unknown-{Guid.NewGuid():N}@test.nl";
        using var client = TestEnvironment.CreateClient();

        var existingResponse = await client.PostAsJsonAsync(ForgotPasswordUrl, new { email = existingEmail });
        var unknownResponse = await client.PostAsJsonAsync(ForgotPasswordUrl, new { email = unknownEmail });

        Assert.AreEqual(existingResponse.StatusCode, unknownResponse.StatusCode,
            "The response must not disclose whether the email address belongs to an account.");
        Assert.AreEqual(HttpStatusCode.OK, unknownResponse.StatusCode);
        Assert.IsNull(await FindLatestEmailAsync(unknownEmail),
            "No reset email should be stored for an unknown account.");
    }

    /// <summary>
    /// AC2: A valid reset link and a secure password change the password,
    /// after which the user can log in with the new password.
    /// </summary>
    [TestMethod]
    [TestProperty("LOG-03", "AC2")]
    public async Task TC_LOG_20_ValidResetLinkAndPassword_ChangesPasswordAndAllowsLogin()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", OriginalPassword);
        using var client = TestEnvironment.CreateClient();
        var resetLink = await RequestResetLinkAsync(client, email);

        var resetResponse = await client.PostAsJsonAsync(ResetPasswordUrl, new
        {
            userId = resetLink.UserId,
            token = resetLink.Token,
            newPassword = NewPassword
        });

        Assert.AreEqual(HttpStatusCode.OK, resetResponse.StatusCode);

        var loginResponse = await client.PostAsJsonAsync(LoginUrl,
            new { email, password = NewPassword });
        Assert.AreEqual(HttpStatusCode.OK, loginResponse.StatusCode,
            "The user should be able to log in with the newly set password.");

        using var oldPasswordClient = TestEnvironment.CreateClient();
        var oldPasswordResponse = await oldPasswordClient.PostAsJsonAsync(LoginUrl,
            new { email, password = OriginalPassword });
        Assert.AreEqual(HttpStatusCode.Unauthorized, oldPasswordResponse.StatusCode,
            "The previous password must no longer work after a successful reset.");
    }

    /// <summary>
    /// AC3: A reset link is single-use. Reusing it must fail and must not change
    /// the password that was set during the first successful reset.
    /// </summary>
    [TestMethod]
    [TestProperty("LOG-03", "AC3")]
    public async Task TC_LOG_21_ReusedResetLink_IsRejectedAndPasswordRemainsUnchanged()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", OriginalPassword);
        using var client = TestEnvironment.CreateClient();
        var resetLink = await RequestResetLinkAsync(client, email);

        var firstReset = await client.PostAsJsonAsync(ResetPasswordUrl, new
        {
            userId = resetLink.UserId,
            token = resetLink.Token,
            newPassword = NewPassword
        });
        Assert.AreEqual(HttpStatusCode.OK, firstReset.StatusCode);

        var secondReset = await client.PostAsJsonAsync(ResetPasswordUrl, new
        {
            userId = resetLink.UserId,
            token = resetLink.Token,
            newPassword = "Ander123!wachtwoord"
        });
        Assert.AreEqual(HttpStatusCode.BadRequest, secondReset.StatusCode,
            "A reset token that has already been used must be rejected.");

        using var loginClient = TestEnvironment.CreateClient();
        var loginWithFirstPassword = await loginClient.PostAsJsonAsync(LoginUrl,
            new { email, password = NewPassword });
        Assert.AreEqual(HttpStatusCode.OK, loginWithFirstPassword.StatusCode,
            "The password set by the first reset must remain valid.");

        using var secondPasswordClient = TestEnvironment.CreateClient();
        var loginWithSecondPassword = await secondPasswordClient.PostAsJsonAsync(LoginUrl,
            new { email, password = "Ander123!wachtwoord" });
        Assert.AreEqual(HttpStatusCode.Unauthorized, loginWithSecondPassword.StatusCode,
            "The rejected second reset must not change the password.");
    }

    /// <summary>
    /// Invalid tokens must be rejected without changing the account password.
    /// </summary>
    [TestMethod]
    [TestProperty("LOG-03", "AC3")]
    public async Task TC_LOG_22_InvalidResetToken_IsRejectedAndPasswordRemainsUnchanged()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", OriginalPassword);
        using var client = TestEnvironment.CreateClient();
        var resetLink = await RequestResetLinkAsync(client, email);

        var response = await client.PostAsJsonAsync(ResetPasswordUrl, new
        {
            userId = resetLink.UserId,
            token = resetLink.Token + "invalid",
            newPassword = NewPassword
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);

        using var loginClient = TestEnvironment.CreateClient();
        var loginWithOriginalPassword = await loginClient.PostAsJsonAsync(LoginUrl,
            new { email, password = OriginalPassword });
        Assert.AreEqual(HttpStatusCode.OK, loginWithOriginalPassword.StatusCode,
            "An invalid reset token must not change the existing password.");
    }

    /// <summary>
    /// A password that does not meet the existing password policy must be rejected
    /// and must not replace the current password.
    /// </summary>
    [TestMethod]
    [TestProperty("LOG-03", "AC2")]
    public async Task TC_LOG_23_InvalidNewPassword_IsRejectedAndPasswordRemainsUnchanged()
    {
        var email = await TestEnvironment.CreateUserAsync("Patient", OriginalPassword);
        using var client = TestEnvironment.CreateClient();
        var resetLink = await RequestResetLinkAsync(client, email);

        var response = await client.PostAsJsonAsync(ResetPasswordUrl, new
        {
            userId = resetLink.UserId,
            token = resetLink.Token,
            newPassword = "weak"
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);

        using var loginClient = TestEnvironment.CreateClient();
        var loginWithOriginalPassword = await loginClient.PostAsJsonAsync(LoginUrl,
            new { email, password = OriginalPassword });
        Assert.AreEqual(HttpStatusCode.OK, loginWithOriginalPassword.StatusCode,
            "A rejected password must not replace the existing password.");
    }

    private static async Task<ResetLink> RequestResetLinkAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync(ForgotPasswordUrl, new { email });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode,
            "The forgot-password request should return the generic success response.");

        var message = await FindLatestEmailAsync(email);
        Assert.IsNotNull(message, "The reset email should be stored by the test mail service.");

        // The email body may be HTML; decode HTML query separators before parsing the URL.
        var body = System.Net.WebUtility.HtmlDecode(message.Body);
        var urlMatch = Regex.Match(body, "https?://[^\\s\"'<>]+", RegexOptions.IgnoreCase);
        Assert.IsTrue(urlMatch.Success, "The email body should contain an absolute reset URL.");

        var uri = new Uri(urlMatch.Value.TrimEnd('.', ',', ')', ']'));
        var query = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(
                parts => Uri.UnescapeDataString(parts[0]),
                parts => Uri.UnescapeDataString(parts[1].Replace("+", " ")),
                StringComparer.OrdinalIgnoreCase);

        Assert.IsTrue(query.TryGetValue("userId", out var userId),
            "The reset URL should contain a userId query parameter.");
        Assert.IsTrue(query.TryGetValue("token", out var token),
            "The reset URL should contain a token query parameter.");
        Assert.IsFalse(string.IsNullOrWhiteSpace(userId));
        Assert.IsFalse(string.IsNullOrWhiteSpace(token));

        return new ResetLink(userId!, token!);
    }

    private static async Task<De_zachte_heelmeester.Models.EmailMessage?> FindLatestEmailAsync(string email)
    {
        using var scope = TestEnvironment.Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.EmailMessages
            .AsNoTracking()
            .Where(message => message.To == email)
            .OrderByDescending(message => message.EmailMessageId)
            .FirstOrDefaultAsync();
    }

    private sealed record ResetLink(string UserId, string Token);
}
