using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace De_zachte_heelmeester.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string InvalidCredentialsMessage = "Het e-mailadres of het wachtwoord klopt niet.";
    private const string CheckEmailMessage = "We hebben je een e-mail gestuurd met een link om in te loggen. De link is 5 minuten geldig.";
    private const string ExpiredLinkMessage = "De link is verlopen. Log opnieuw in.";
    private const string InvalidLinkMessage = "De link is ongeldig. Log opnieuw in.";

    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly ILoginLinkService _loginLinks;
    private readonly LoginOptions _loginOptions;

    public AuthController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        ILoginLinkService loginLinks,
        IOptions<LoginOptions> loginOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _loginLinks = loginLinks;
        _loginOptions = loginOptions.Value;
    }

    /// <summary>
    /// Logs the user in with email address and password and returns the user's roles.
    /// With email verification on, the user gets an email with a link instead (LOG-04).
    /// </summary>
    /// <response code="200">Logged in, or the email with the link is sent.</response>
    /// <response code="401">The email address or password is incorrect.</response>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            return Unauthorized(new { message = InvalidCredentialsMessage });
        }

        if (_loginOptions.RequireEmailVerification)
        {
            // Only check the password, don't log in yet
            var check = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
            if (!check.Succeeded)
            {
                return Unauthorized(new { message = InvalidCredentialsMessage });
            }

            await _loginLinks.SendLinkAsync(user.Id, user.Email!, _loginOptions.VerifyUrl);
            return Ok(new { verificationRequired = true, message = CheckEmailMessage });
        }

        var result = await _signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            return Unauthorized(new { message = InvalidCredentialsMessage });
        }

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new { roles });
    }

    /// <summary>
    /// Checks the link from the email and logs the user in (LOG-04).
    /// </summary>
    /// <response code="200">Logged in. The authentication cookie is set.</response>
    /// <response code="400">The link is expired or invalid.</response>
    [HttpPost("verify-link")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyLink([FromBody] VerifyLinkRequest request)
    {
        var result = await _loginLinks.VerifyLinkAsync(request.Token);

        if (result.Status == LoginLinkStatus.Expired)
        {
            return BadRequest(new { message = ExpiredLinkMessage });
        }

        if (result.Status != LoginLinkStatus.Success)
        {
            return BadRequest(new { message = InvalidLinkMessage });
        }

        var user = await _userManager.FindByIdAsync(result.UserId!);
        if (user == null)
        {
            return BadRequest(new { message = InvalidLinkMessage });
        }

        await _signInManager.SignInAsync(user, isPersistent: false);

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new { roles });
    }

    /// <summary>
    /// Returns the email address and roles of the logged-in user.
    /// </summary>
    /// <response code="200">The user is logged in.</response>
    /// <response code="401">The user is not logged in.</response>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized();
        }

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new { email = user.Email, roles });
    }
}
