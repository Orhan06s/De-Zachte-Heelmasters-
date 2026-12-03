using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;

namespace DeZachteHeelmeestersTests.Login;

/// <summary>
/// LOG-04 unit tests for LoginLinkService, with a fake repository, mail service and clock.
/// </summary>
[TestClass]
public class LoginLinkServiceTests
{
    private const string VerifyUrl = "http://localhost:5173/inloggen/verifieren";

    private FakeClock _clock = null!;
    private FakeLoginLinkRepository _links = null!;
    private FakeMailService _mail = null!;
    private LoginLinkService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        // The link is created at 10:00:00
        _clock = new FakeClock(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero));
        _links = new FakeLoginLinkRepository();
        _mail = new FakeMailService();
        _service = new LoginLinkService(_links, _clock, _mail);
    }

    // AC1: the user clicks the link within 5 minutes and is logged in
    [TestMethod]
    [TestProperty("LOG-04", "AC1")]
    public async Task VerifyLink_WithinFiveMinutes_ReturnsSuccess()
    {
        var token = await _service.CreateLinkAsync("user-1");
        _clock.Advance(TimeSpan.FromMinutes(4));

        var result = await _service.VerifyLinkAsync(token);

        Assert.AreEqual(LoginLinkStatus.Success, result.Status);
        Assert.AreEqual("user-1", result.UserId);
    }

    // AC2: boundary value 10:05:01, the link is expired
    [TestMethod]
    [TestProperty("LOG-04", "AC2")]
    public async Task TC_LOG_03_LinkAt100501_ReturnsExpired()
    {
        var token = await _service.CreateLinkAsync("user-1");
        _clock.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));

        var result = await _service.VerifyLinkAsync(token);

        Assert.AreEqual(LoginLinkStatus.Expired, result.Status);
        Assert.IsNull(result.UserId);
    }

    // A link that does not exist is never accepted
    [TestMethod]
    public async Task VerifyLink_UnknownToken_ReturnsInvalid()
    {
        var result = await _service.VerifyLinkAsync("does-not-exist");

        Assert.AreEqual(LoginLinkStatus.Invalid, result.Status);
        Assert.IsNull(result.UserId);
    }

    // A link can only be used once
    [TestMethod]
    public async Task VerifyLink_UsedTwice_ReturnsInvalidSecondTime()
    {
        var token = await _service.CreateLinkAsync("user-1");
        await _service.VerifyLinkAsync(token);

        var result = await _service.VerifyLinkAsync(token);

        Assert.AreEqual(LoginLinkStatus.Invalid, result.Status);
    }

    // AC1: the user gets an email with a link that logs him in
    [TestMethod]
    [TestProperty("LOG-04", "AC1")]
    public async Task SendLink_SendsEmailWithWorkingLink()
    {
        await _service.SendLinkAsync("user-1", "patient@test.nl", VerifyUrl);

        Assert.AreEqual("patient@test.nl", _mail.LastTo);
        StringAssert.Contains(_mail.LastBody, VerifyUrl + "?token=");

        var token = System.Text.RegularExpressions.Regex.Match(_mail.LastBody!, "token=([0-9A-F]+)").Groups[1].Value;
        var result = await _service.VerifyLinkAsync(token);
        Assert.AreEqual(LoginLinkStatus.Success, result.Status);
    }

    // The email only contains a link, no personal data
    [TestMethod]
    public async Task SendLink_EmailContainsNoUserId()
    {
        await _service.SendLinkAsync("user-1", "patient@test.nl", VerifyUrl);

        Assert.IsFalse(_mail.LastBody!.Contains("user-1"));
    }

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
    /// Keeps the links in a list instead of the database.
    /// </summary>
    private class FakeLoginLinkRepository : ILoginLinkRepository
    {
        private readonly List<LoginLink> _links = new();

        public Task AddAsync(LoginLink link)
        {
            link.LoginLinkId = _links.Count + 1;
            _links.Add(link);
            return Task.CompletedTask;
        }

        public Task<LoginLink?> GetByTokenHashAsync(string tokenHash)
        {
            return Task.FromResult(_links.FirstOrDefault(l => l.TokenHash == tokenHash));
        }

        public Task<bool> TryMarkAsUsedAsync(int loginLinkId, DateTime usedAt)
        {
            var link = _links.FirstOrDefault(l => l.LoginLinkId == loginLinkId && l.UsedAt == null);
            if (link == null)
            {
                return Task.FromResult(false);
            }

            link.UsedAt = usedAt;
            return Task.FromResult(true);
        }
    }

    /// <summary>
    /// Remembers the last email instead of sending it.
    /// </summary>
    private class FakeMailService : IMailService
    {
        public string? LastTo { get; private set; }
        public string? LastBody { get; private set; }

        public Task SendAsync(string to, string subject, string body)
        {
            LastTo = to;
            LastBody = body;
            return Task.CompletedTask;
        }
    }
}