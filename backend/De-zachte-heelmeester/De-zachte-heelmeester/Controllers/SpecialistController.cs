using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Security.Claims;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// Endpoints for a specialist to see his own appointments.
/// </summary>
[ApiController]
[Route("api/specialist")]
[Authorize(Roles = "Specialist")]
public class SpecialistController : ControllerBase
{
    // Text shown to the specialist
    private const string NoEmployeeMessage = "Bij dit account zijn geen gegevens van een specialist gevonden.";

    private readonly IPlanningService _planningService;

    public SpecialistController(IPlanningService planningService)
    {
        _planningService = planningService;
    }

    /// <summary>
    /// Returns the appointments of the logged-in specialist on one day, earliest first.
    /// </summary>
    /// <response code="200">List of appointments. Empty when the specialist has no appointments on this day.</response>
    /// <response code="400">The date is missing or not a valid date.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Specialist.</response>
    /// <response code="404">The user has the role Specialist, but no employee details.</response>
    [HttpGet("planning")]
    [ProducesResponseType(typeof(List<PlanningItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPlanning([FromQuery, BindRequired] DateOnly date)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _planningService.GetPlanningAsync(userId, date);
        if (!result.SpecialistFound)
        {
            return NotFound(new { message = NoEmployeeMessage });
        }

        return Ok(result.Items);
    }
}
