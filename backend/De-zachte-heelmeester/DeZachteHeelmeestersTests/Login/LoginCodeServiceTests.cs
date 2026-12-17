using System.Text.RegularExpressions;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;
using Microsoft.Extensions.Options;

namespace DeZachteHeelmeestersTests.Login;

/// <summary>
/// LOG-04 unit tests for LoginCodeService, with a fake repository, mail service and clock.
/// </summary>
[TestClass]
public class LoginCodeServiceTests
{
    private const string TeacherEmail = "docent@avans.nl";

    private FakeClock _clock = null!;
    private FakeLoginCodeRepository _codes = null!;
    private FakeMailService _mail = null!;
    private LoginCodeService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        // The code is created at 10:00:00
        _clock = new FakeClock(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero));
        _codes = new FakeLoginCodeRepository();
        _mail = new FakeMailService();
        _service = CreateService(new TestDataOptions());
    }

    // AC1: the user types the code within 5 minutes and is logged in
    [TestMethod]
    [TestProperty("LOG-04", "AC1")]
    public async Task VerifyCode_WithinFiveMinutes_ReturnsSuccess()
    {
        var code = await _service.CreateCodeAsync("user-1");
        _clock.Advance(TimeSpan.FromMinutes(4));

        var status = await _service.VerifyCodeAsync("user-1", code);

        Assert.AreEqual(LoginCodeStatus.Success, status);
    }

    // AC2: boundary value 10:05:01, the code is expired
    [TestMethod]
    [TestProperty("LOG-04", "AC2")]
    public async Task TC_LOG_03_CodeAt100501_ReturnsExpired()
    {
        var code = await _service.CreateCodeAsync("user-1");
        _clock.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));

        var status = await _service.VerifyCodeAsync("user-1", code);

        Assert.AreEqual(LoginCodeStatus.Expired, status);
    }

    // A wrong code does not log in, but the user can try again
    [TestMethod]
    public async Task VerifyCode_WrongCode_ReturnsWrongCode()
    {
        var code = await _service.CreateCodeAsync("user-1");

        var status = await _service.VerifyCodeAsync("user-1", OtherCode(code));

        Assert.AreEqual(LoginCodeStatus.WrongCode, status);
    }

    // After 5 wrong tries even the right code no longer works, so the code can't be guessed
    [TestMethod]
    public async Task VerifyCode_FiveWrongTries_CodeStopsWorking()
    {
        var code = await _service.CreateCodeAsync("user-1");
        for (var i = 0; i < LoginCodeService.MaxFailedAttempts; i++)
        {
            await _service.VerifyCodeAsync("user-1", OtherCode(code));
        }

        var status = await _service.VerifyCodeAsync("user-1", code);

        Assert.AreEqual(LoginCodeStatus.Invalid, status);
    }

    // A code can only be used once
    [TestMethod]
    public async Task VerifyCode_UsedTwice_ReturnsInvalidSecondTime()
    {
        var code = await _service.CreateCodeAsync("user-1");
        await _service.VerifyCodeAsync("user-1", code);

        var status = await _service.VerifyCodeAsync("user-1", code);

        Assert.AreEqual(LoginCodeStatus.Invalid, status);
    }

    // Only the newest code works: after logging in again the old code is no longer valid
    [TestMethod]
    public async Task VerifyCode_OldCodeAfterNewLogin_DoesNotWork()
    {
        var oldCode = await _service.CreateCodeAsync("user-1");
        var newCode = await _service.CreateCodeAsync("user-1");
        if (oldCode == newCode)
        {
            Assert.Inconclusive("Both random codes are the same, run the test again.");
        }

        var status = await _service.VerifyCodeAsync("user-1", oldCode);

        Assert.AreEqual(LoginCodeStatus.WrongCode, status);
    }

    // A code only works for the user it was made for
    [TestMethod]
    public async Task VerifyCode_CodeOfOtherUser_DoesNotWork()
    {
        var code = await _service.CreateCodeAsync("user-1");

        var status = await _service.VerifyCodeAsync("user-2", code);

        Assert.AreEqual(LoginCodeStatus.Invalid, status);
    }

    // AC1: the user gets an email with a 6-digit code that logs him in
    [TestMethod]
    [TestProperty("LOG-04", "AC1")]
    public async Task SendCode_SendsEmailWithWorkingCode()
    {
        await _service.SendCodeAsync("user-1", "patient@test.nl");

        Assert.AreEqual(1, _mail.Sent.Count);
        Assert.AreEqual("patient@test.nl", _mail.Sent[0].To);

        var code = CodeFrom(_mail.Sent[0].Body);
        var status = await _service.VerifyCodeAsync("user-1", code);
        Assert.AreEqual(LoginCodeStatus.Success, status);
    }

    // The email only contains the code, no personal data
    [TestMethod]
    public async Task SendCode_EmailContainsNoUserId()
    {
        await _service.SendCodeAsync("user-1", "patient@test.nl");

        Assert.IsFalse(_mail.Sent[0].Body.Contains("user-1"));
    }

    // Feedback: the teacher also gets the code when he logs in with a test account
    [TestMethod]
    public async Task SendCode_TestAccount_AlsoSendsCodeToTeacher()
    {
        _service = CreateService(new TestDataOptions { Email = "zachteheelmeester@gmail.com", CodeCopyTo = TeacherEmail });

        await _service.SendCodeAsync("user-1", "zachteheelmeester+patient@gmail.com");

        Assert.AreEqual(2, _mail.Sent.Count);
        Assert.AreEqual("zachteheelmeester+patient@gmail.com", _mail.Sent[0].To);
        Assert.AreEqual(TeacherEmail, _mail.Sent[1].To);
        Assert.AreEqual(CodeFrom(_mail.Sent[0].Body), CodeFrom(_mail.Sent[1].Body));
    }

    // A normal account never sends its code to the teacher
    [TestMethod]
    public async Task SendCode_NormalAccount_NoCopyToTeacher()
    {
        _service = CreateService(new TestDataOptions { Email = "zachteheelmeester@gmail.com", CodeCopyTo = TeacherEmail });

        await _service.SendCodeAsync("user-1", "jan@gmail.com");

        Assert.AreEqual(1, _mail.Sent.Count);
        Assert.AreEqual("jan@gmail.com", _mail.Sent[0].To);
    }

    // The code of a test account can go to more people, like the teacher and the team members (separated by ;)
    [TestMethod]
    public async Task SendCode_TestAccount_SendsCodeToEveryCopyAddress()
    {
        _service = CreateService(new TestDataOptions
        {
            Email = "zachteheelmeester@gmail.com",
            CodeCopyTo = $"{TeacherEmail}; teamlid1@gmail.com;teamlid2@gmail.com"
        });

        await _service.SendCodeAsync("user-1", "zachteheelmeester+patient@gmail.com");

        CollectionAssert.AreEqual(
            new List<string> { "zachteheelmeester+patient@gmail.com", TeacherEmail, "teamlid1@gmail.com", "teamlid2@gmail.com" },
            _mail.Sent.Select(m => m.To).ToList());
    }

    private LoginCodeService CreateService(TestDataOptions testData) =>
        new(_codes, _clock, _mail, Options.Create(testData));

    private static string CodeFrom(string body) => Regex.Match(body, @"\b(\d{6})\b").Groups[1].Value;

    private static string OtherCode(string code) => code == "000000" ? "111111" : "000000";

    /// <summary>
    /// A clock that the test can move forward, so we don't have to wait 5 real minutes.
    /// </summary>
    private class FakeClock : TimeProvider
    {
        private DateTimeOffset _now;

        public FakeClock(DateTimeOffset start)
        {
            _now = start;
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan time)
        {
            _now = _now.Add(time);
        }
    }

    /// <summary>
    /// Keeps the codes in a list instead of the database.
    /// </summary>
    private class FakeLoginCodeRepository : ILoginCodeRepository
    {
        private readonly List<LoginCode> _codes = new();

        public Task AddAsync(LoginCode code)
        {
            code.LoginCodeId = _codes.Count + 1;
            _codes.Add(code);
            return Task.CompletedTask;
        }

        // Returns a copy, like the database does, so later changes don't change it
        public Task<LoginCode?> GetLatestAsync(string userId)
        {
            var code = _codes.Where(c => c.UserId == userId).OrderByDescending(c => c.LoginCodeId).FirstOrDefault();
            if (code == null)
            {
                return Task.FromResult<LoginCode?>(null);
            }

            return Task.FromResult<LoginCode?>(new LoginCode
            {
                LoginCodeId = code.LoginCodeId,
                UserId = code.UserId,
                CodeHash = code.CodeHash,
                ExpiresAt = code.ExpiresAt,
                UsedAt = code.UsedAt,
                FailedAttempts = code.FailedAttempts
            });
        }

        public Task AddFailedAttemptAsync(int loginCodeId)
        {
            _codes.First(c => c.LoginCodeId == loginCodeId).FailedAttempts++;
            return Task.CompletedTask;
        }

        public Task<bool> TryMarkAsUsedAsync(int loginCodeId, DateTime usedAt, int maxFailedAttempts)
        {
            var code = _codes.FirstOrDefault(c =>
                c.LoginCodeId == loginCodeId && c.UsedAt == null && c.FailedAttempts < maxFailedAttempts);
            if (code == null)
            {
                return Task.FromResult(false);
            }

            code.UsedAt = usedAt;
            return Task.FromResult(true);
        }
    }

    /// <summary>
    /// Remembers the emails instead of sending them.
    /// </summary>
    private class FakeMailService : IMailService
    {
        public List<(string To, string Body)> Sent { get; } = new();

        public Task SendAsync(string to, string subject, string body)
        {
            Sent.Add((to, body));
            return Task.CompletedTask;
        }
    }
}