using System.Security.Claims;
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
    private const string CheckEmailMessage = "We hebben je een e-mail gestuurd met een code. Vul de code hieronder in. De code is 5 minuten geldig.";
    private const string WrongCodeMessage = "De code klopt niet. Probeer het opnieuw.";
    private const string ExpiredCodeMessage = "De code is verlopen. Log opnieuw in.";
    private const string InvalidCodeMessage = "Deze code werkt niet meer. Log opnieuw in.";
    private const string NoRoleMessage = "Je account heeft nog geen rol. Neem contact op met de beheerder.";
    private const string UnknownRoleMessage = "Je hebt deze rol niet.";

    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly ILoginCodeService _loginCodes;
    private readonly IRoleSignInService _roleSignIn;
    private readonly ITestReferralService _testReferrals;
    private readonly LoginOptions _loginOptions;

    public AuthController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        ILoginCodeService loginCodes,
        IRoleSignInService roleSignIn,
        ITestReferralService testReferrals,
        IOptions<LoginOptions> loginOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _loginCodes = loginCodes;
        _roleSignIn = roleSignIn;
        _testReferrals = testReferrals;
        _loginOptions = loginOptions.Value;
    }

    /// <summary>
    /// Logs the user in with email address and password and returns the user's roles.
    /// With email verification on, the user gets an email with a code instead (LOG-04).
    /// LOG-05: with more roles the frontend lets the user choose one (select-role). An account without a role cannot log in.
    /// </summary>
    /// <response code="200">Logged in, or the email with the code is sent.</response>
    /// <response code="401">The email address or password is incorrect.</response>
    /// <response code="403">The account has no role yet. The user is not logged in.</response>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            return Unauthorized(new { message = InvalidCredentialsMessage });
        }

        // Only check the password, don't log in yet
        var check = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
        if (!check.Succeeded)
        {
            return Unauthorized(new { message = InvalidCredentialsMessage });
        }

        // LOG-05 AC4: an account without a role is not logged in and gets no code
        var roles = await _roleSignIn.GetRolesAsync(user);
        if (roles.Count == 0)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = NoRoleMessage });
        }

        if (_loginOptions.RequireEmailVerification)
        {
            await _loginCodes.SendCodeAsync(user.Id, user.Email!);
            return Ok(new { verificationRequired = true, message = CheckEmailMessage });
        }

        await _roleSignIn.SignInAsync(user);
        // Test data on test and acceptatie: a patient always has a referral to make an appointment with
        await _testReferrals.AddReferralsIfNeededAsync(user.Id);
        return Ok(new { roles });
    }

    /// <summary>
    /// Checks the code from the email and logs the user in (LOG-04).
    /// </summary>
    /// <response code="200">Logged in. The authentication cookie is set.</response>
    /// <response code="400">The code is wrong, expired or no longer usable.
    /// With logInAgain = true the user has to log in again for a new code.</response>
    /// <response code="403">The account has no role anymore. The user is not logged in.</response>
    [HttpPost("verify-code")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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

        // LOG-05 AC4: the role can be taken away between the password and the code
        var roles = await _roleSignIn.GetRolesAsync(user);
        if (roles.Count == 0)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = NoRoleMessage, logInAgain = true });
        }

        await _roleSignIn.SignInAsync(user);
        // Test data on test and acceptatie: a patient always has a referral to make an appointment with
        await _testReferrals.AddReferralsIfNeededAsync(user.Id);
        return Ok(new { roles });
    }

    /// <summary>
    /// LOG-05 AC3: a user with more roles chooses as who he continues.
    /// After that he is logged in with only that role, so he only sees and does what belongs to it.
    /// </summary>
    /// <response code="200">Logged in with only the chosen role.</response>
    /// <response code="400">The user does not have this role. Nothing changes.</response>
    /// <response code="401">The user is not logged in.</response>
    [Authorize]
    [HttpPost("select-role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SelectRole([FromBody] SelectRoleRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized();
        }

        if (!await _roleSignIn.SignInAsRoleAsync(user, request.Role))
        {
            return BadRequest(new { message = UnknownRoleMessage });
        }

        return Ok(new { roles = new[] { request.Role } });
    }
    
    /// <summary>
    /// Logs the user out. The authentication cookie is removed.
    /// </summary>
    /// <response code="204">Logged out.</response>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    /// <summary>
    /// Returns the email address and roles of the logged-in user.
    /// LOG-05: roles are the roles he is logged in with now, availableRoles are all roles of his account.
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

        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var availableRoles = await _roleSignIn.GetRolesAsync(user);
        return Ok(new { email = user.Email, roles, availableRoles });
    }
}