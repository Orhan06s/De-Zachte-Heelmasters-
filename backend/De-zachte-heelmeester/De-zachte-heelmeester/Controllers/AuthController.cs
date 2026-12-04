using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace De_zachte_heelmeester.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string InvalidCredentialsMessage = "Het e-mailadres of het wachtwoord klopt niet.";

    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly RoleLoginService _roleLoginService;

    public AuthController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        RoleLoginService roleLoginService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _roleLoginService = roleLoginService;
    }

    /// <summary>
    /// Logs the user in with email address and password and returns the user's roles.
    /// </summary>
    /// <response code="200">Logged in. The authentication cookie is set.</response>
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

        var result = await _signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            return Unauthorized(new { message = InvalidCredentialsMessage });
        }

        // Resolve assigned roles and determine target start page (LOG-05)
        var roleResult = await _roleLoginService.ResolveLoginRolesAsync(user);
        if (!roleResult.IsSuccess)
        {
            // Revoke the authentication cookie because accounts without a role cannot log in
            await _signInManager.SignOutAsync();
            return Unauthorized(new { message = roleResult.ErrorMessage });
        }

        return Ok(new
        {
            roles = roleResult.AvailableRoles,
            activeRole = roleResult.ActiveRole,
            requiresRoleSelection = roleResult.RequiresRoleSelection,
            redirectPath = roleResult.RedirectPath
        });
    }

    /// <summary>
    /// Validates and selects the active role for a logged-in user with multiple roles.
    /// </summary>
    /// <response code="200">Role selected. Returns the active role and redirect path.</response>
    /// <response code="400">The user does not have access to the selected role.</response>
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

        var roleResult = await _roleLoginService.SelectRoleAsync(user, request.Role);
        if (!roleResult.IsSuccess)
        {
            return BadRequest(new { message = roleResult.ErrorMessage });
        }

        return Ok(new
        {
            activeRole = roleResult.ActiveRole,
            redirectPath = roleResult.RedirectPath
        });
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

public class SelectRoleRequest
{
    public string Role { get; set; } = string.Empty;
}