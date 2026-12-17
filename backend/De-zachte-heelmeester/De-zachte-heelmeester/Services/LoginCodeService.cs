using System.Security.Cryptography;
using System.Text;
using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using Microsoft.Extensions.Options;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// Creates, emails and checks 6-digit login codes that are valid for 5 minutes (LOG-04).
/// </summary>
public class LoginCodeService : ILoginCodeService
{
    private static readonly TimeSpan ValidFor = TimeSpan.FromMinutes(5);

    // After 5 wrong tries the code stops working, so nobody can guess it
    public const int MaxFailedAttempts = 5;

    private readonly ILoginCodeRepository _codes;
    private readonly TimeProvider _clock;
    private readonly IMailService _mail;
    private readonly TestDataOptions _testData;

    public LoginCodeService(ILoginCodeRepository codes, TimeProvider clock, IMailService mail, IOptions<TestDataOptions> testData)
    {
        _codes = codes;
        _clock = clock;
        _mail = mail;
        _testData = testData.Value;
    }

    /// <summary>
    /// Creates a new code for the user and returns it, so it can go in the email.
    /// </summary>
    public async Task<string> CreateCodeAsync(string userId)
    {
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var now = _clock.GetUtcNow().UtcDateTime;

        await _codes.AddAsync(new LoginCode
        {
            UserId = userId,
            CodeHash = Hash(code),
            ExpiresAt = now.Add(ValidFor)
        });

        return code;
    }

    /// <summary>
    /// Creates a code and emails it to the user.
    /// For a test account the code also goes to every address in TestData:CodeCopyTo (like the teacher and the team), when that is set.
    /// </summary>
    public async Task SendCodeAsync(string userId, string email)
    {
        var code = await CreateCodeAsync(userId);

        var body =
            $"Je code om in te loggen is: {code}\n\n" +
            "De code is 5 minuten geldig.\n\n" +
            "Heb je niet geprobeerd in te loggen? Dan kun je deze e-mail negeren.";

        await _mail.SendAsync(email, "Je inlogcode voor De zachte heelmeesters", body);

        foreach (var copyTo in CopyAddressesFor(email))
        {
            await _mail.SendAsync(copyTo, $"Inlogcode voor testaccount {email}", body);
        }
    }

    // The addresses in TestData:CodeCopyTo, separated by ; but only for a test account
    private string[] CopyAddressesFor(string email)
    {
        if (string.IsNullOrEmpty(_testData.CodeCopyTo) || !DbSeeder.IsTestEmail(email, _testData.Email))
        {
            return [];
        }

        return _testData.CodeCopyTo.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// Checks the code the user typed in. Only the newest code works, once, within 5 minutes.
    /// </summary>
    public async Task<LoginCodeStatus> VerifyCodeAsync(string userId, string code)
    {
        var loginCode = await _codes.GetLatestAsync(userId);

        if (loginCode == null || loginCode.UsedAt != null || loginCode.FailedAttempts >= MaxFailedAttempts)
        {
            return LoginCodeStatus.Invalid;
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        if (now > loginCode.ExpiresAt)
        {
            return LoginCodeStatus.Expired;
        }

        if (Hash((code ?? string.Empty).Trim()) != loginCode.CodeHash)
        {
            await _codes.AddFailedAttemptAsync(loginCode.LoginCodeId);

            // The fifth wrong try blocks the code
            return loginCode.FailedAttempts + 1 >= MaxFailedAttempts
                ? LoginCodeStatus.Invalid
                : LoginCodeStatus.WrongCode;
        }

        // Only one request can mark the code as used, and not after too many wrong tries
        if (!await _codes.TryMarkAsUsedAsync(loginCode.LoginCodeId, now, MaxFailedAttempts))
        {
            return LoginCodeStatus.Invalid;
        }

        return LoginCodeStatus.Success;
    }

    private static string Hash(string code)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
        return Convert.ToHexString(bytes);
    }
}