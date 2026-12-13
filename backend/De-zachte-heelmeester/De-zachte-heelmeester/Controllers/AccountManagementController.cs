using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// Endpoints that only a user with the role Beheerder may use: create accounts and change roles (BEH-01).
/// </summary>
[ApiController]
[Route("api/admin/accounts")]
[Authorize(Roles = "Beheerder")]
public class AccountManagementController : ControllerBase
{
    private readonly IAccountManagementService _accountManagementService;

    public AccountManagementController(IAccountManagementService accountManagementService)
    {
        _accountManagementService = accountManagementService;
    }

    /// <summary>
    /// Returns all accounts with their roles, for the overview of the beheerder.
    /// </summary>
    /// <response code="200">The list of accounts.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Beheerder.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<UserRoleOverview>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUsers([FromQuery] UserFilter filter)
    {
        return Ok(await _accountManagementService.GetAllUsersAsync(filter));
    }

    /// <summary>
    /// Returns the specialisms a specialist can have, for the dropdown.
    /// These are the specializations from the list of care treatments, each once and in alphabetical order (AC2).
    /// </summary>
    /// <response code="200">The list of specialisms.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Beheerder.</response>
    [HttpGet("specializations")]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult GetSpecializations()
    {
        return Ok(_accountManagementService.GetSpecializations());
    }

    /// <summary>
    /// Creates an account for a huisarts, specialist or administratief medewerker (AC1, AC2).
    /// The account gets only the chosen role. Only a specialist gets an Employee with his specialisms.
    /// </summary>
    /// <response code="201">The account is created.</response>
    /// <response code="400">Something is missing or wrong, for example the email address already exists (AC4).
    /// Each error says which field it belongs to. Nothing is created.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Beheerder.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(List<AccountError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountRequest request)
    {
        var errors = await _accountManagementService.CreateEmployeeAccountAsync(request);
        if (errors.Count > 0)
        {
            return BadRequest(new { errors });
        }

        return StatusCode(StatusCodes.Status201Created);
    }

    /// <summary>
    /// Changes the role of an account to huisarts, specialist or administratief medewerker (AC3, AC5).
    /// The role Patient always stays. A specialist who gets another role loses his specialisms.
    /// </summary>
    /// <response code="200">The role is changed.</response>
    /// <response code="400">Something is missing or wrong, or the user does not exist.
    /// Each error says which field it belongs to. Nothing is changed.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Beheerder.</response>
    [HttpPut("role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<AccountError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangeRole([FromBody] ChangeRoleRequest request)
    {
        var errors = await _accountManagementService.ChangeUserRoleAsync(
            request.UserId,
            request.NewRole,
            request.Specializations);

        if (errors.Count > 0)
        {
            return BadRequest(new { errors });
        }

        return Ok();
    }
}