using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using De_zachte_heelmeester.Validators;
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
    private const string CheckEmailMessage = "We hebben je een e-mail gestuurd met een code. Vul de code hieronder in. De code is 5 minuten geldig.";
    private const string WrongCodeMessage = "De code klopt niet. Probeer het opnieuw.";
    private const string ExpiredCodeMessage = "De code is verlopen. Log opnieuw in.";
    private const string InvalidCodeMessage = "Deze code werkt niet meer. Log opnieuw in.";

    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly ILoginCodeService _loginCodes;
    private readonly LoginOptions _loginOptions;
    private readonly IMailService _mailService;

    public AuthController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        ILoginCodeService loginCodes,
        IOptions<LoginOptions> loginOptions,
        IMailService mailService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _loginCodes = loginCodes;
        _loginOptions = loginOptions.Value;
        _mailService = mailService;
    }

    /// <summary>
    /// Logs the user in with email address and password and returns the user's roles.
    /// With email verification on, the user gets an email with a code instead (LOG-04).
    /// </summary>
    /// <response code="200">Logged in, or the email with the code is sent.</response>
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

            await _loginCodes.SendCodeAsync(user.Id, user.Email!);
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
    /// Checks the code from the email and logs the user in (LOG-04).
    /// </summary>
    /// <response code="200">Logged in. The authentication cookie is set.</response>
    /// <response code="400">The code is wrong, expired or no longer usable.
    /// With logInAgain = true the user has to log in again for a new code.</response>
    [HttpPost("verify-code")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyCode([FromBody] VerifyCodeRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            return BadRequest(new { message = InvalidCodeMessage, logInAgain = true });
        }

        var status = await _loginCodes.VerifyCodeAsync(user.Id, request.Code);

        if (status == LoginCodeStatus.WrongCode)
        {
            return BadRequest(new { message = WrongCodeMessage, logInAgain = false });
        }

        if (status == LoginCodeStatus.Expired)
        {
            return BadRequest(new { message = ExpiredCodeMessage, logInAgain = true });
        }

        if (status != LoginCodeStatus.Success)
        {
            return BadRequest(new { message = InvalidCodeMessage, logInAgain = true });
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


    /// <summary>
    /// Sends a password-reset link when the email address belongs to an account.
    /// The response is deliberately identical for known and unknown addresses.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || string.IsNullOrEmpty(user.Email))
        {
            return Ok(new { message = "Als dit e-mailadres bij ons bekend is, ontvang je een e-mail met een link om je wachtwoord opnieuw in te stellen." });
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var resetUrl = FrontendUrls.CreatePasswordResetUrl(
            Request, user.Id, token);
        var subject = "Wachtwoord opnieuw instellen";
        var body = $"Je hebt gevraagd om je wachtwoord opnieuw in te stellen.\n\n" +
                   $"Open de volgende link om een nieuw wachtwoord in te stellen: {resetUrl}\n\n" +
                   "Heb je dit niet aangevraagd? Dan kun je deze e-mail veilig negeren.";

        await _mailService.SendAsync(user.Email, subject, body);

        return Ok(new { message = "Als dit e-mailadres bij ons bekend is, ontvang je een e-mail met een link om je wachtwoord opnieuw in te stellen." });
    }

    /// <summary>
    /// Validates a password-reset token and sets the user's new password.
    /// Identity invalidates the token after a successful reset by updating the security stamp.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) ||
            string.IsNullOrWhiteSpace(request.Token) ||
            string.IsNullOrEmpty(request.NewPassword))
        {
            return BadRequest(new { message = "De link of het nieuwe wachtwoord is ongeldig." });
        }

        // Keep the complete application password policy, including the rule that
        // Identity's built-in password validator does not cover (three repeated characters).
        var passwordErrors = PasswordPolicy.Validate(request.NewPassword);
        if (passwordErrors.Count > 0)
        {
            return BadRequest(new { message = string.Join(" ", passwordErrors) });
        }

        var user = await _userManager.FindByIdAsync(request.UserId);
        if (user == null)
        {
            return BadRequest(new { message = "Deze link is niet meer geldig. Vraag een nieuwe link aan." });
        }

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Deze link is niet meer geldig. Vraag een nieuwe link aan." });
        }

        return Ok(new { message = "Je wachtwoord is gewijzigd. Je kunt nu inloggen met je nieuwe wachtwoord." });
    }
}