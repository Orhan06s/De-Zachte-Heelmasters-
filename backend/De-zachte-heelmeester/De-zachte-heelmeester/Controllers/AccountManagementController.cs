using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// Endpoints for a system administrator (Beheerder) to create accounts and manage roles.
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

    [HttpGet]
    [ProducesResponseType(typeof(List<UserRoleOverview>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _accountManagementService.GetAllUsersAsync();
        return Ok(users);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountRequest request)
    {
        var errors = await _accountManagementService.CreateEmployeeAccountAsync(request);

        if (errors.Count > 0)
        {
            return BadRequest(new { errors });
        }

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPut("role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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