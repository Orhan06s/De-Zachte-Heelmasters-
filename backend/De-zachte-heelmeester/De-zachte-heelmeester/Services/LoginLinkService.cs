using System.Security.Cryptography;
using System.Text;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// Creates, emails and checks login links that are valid for 5 minutes (LOG-04).
/// </summary>
public class LoginLinkService : ILoginLinkService
{
    private static readonly TimeSpan ValidFor = TimeSpan.FromMinutes(5);

    private readonly ILoginLinkRepository _links;
    private readonly TimeProvider _clock;
    private readonly IMailService _mail;

    public LoginLinkService(ILoginLinkRepository links, TimeProvider clock, IMailService mail)
    {
        _links = links;
        _clock = clock;
        _mail = mail;
    }

    /// <summary>
    /// Creates a new link for the user and returns the token that goes in the email.
    /// </summary>
    public async Task<string> CreateLinkAsync(string userId)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var now = _clock.GetUtcNow().UtcDateTime;

        await _links.AddAsync(new LoginLink
        {
            UserId = userId,
            TokenHash = Hash(token),
            ExpiresAt = now.Add(ValidFor)
        });

        return token;
    }

    /// <summary>
    /// Creates a link and emails it to the user.
    /// </summary>
    public async Task SendLinkAsync(string userId, string email, string verifyUrl)
    {
        var token = await CreateLinkAsync(userId);
        var link = $"{verifyUrl}?token={token}";

        var body =
            "Klik op de link hieronder om in te loggen. De link is 5 minuten geldig.\n\n" +
            $"{link}\n\n" +
            "Heb je niet geprobeerd in te loggen? Dan kun je deze e-mail negeren.";

        await _mail.SendAsync(email, "Inloggen bij De zachte heelmeesters", body);
    }

    /// <summary>
    /// Checks the token from the link. A link works once and only within 5 minutes.
    /// </summary>
    public async Task<LoginLinkResult> VerifyLinkAsync(string token)
    {
        var link = await _links.GetByTokenHashAsync(Hash(token));

        if (link == null || link.UsedAt != null)
        {
            return new LoginLinkResult(LoginLinkStatus.Invalid, null);
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        if (now > link.ExpiresAt)
        {
            return new LoginLinkResult(LoginLinkStatus.Expired, null);
        }

        // Only one request can mark the link as used
        if (!await _links.TryMarkAsUsedAsync(link.LoginLinkId, now))
        {
            return new LoginLinkResult(LoginLinkStatus.Invalid, null);
        }

        return new LoginLinkResult(LoginLinkStatus.Success, link.UserId);
    }

    private static string Hash(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }
}