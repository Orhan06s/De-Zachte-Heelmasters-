using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// Endpoints for asking access to a medical record (TOE-02). The specialist asks, the patient answers.
/// </summary>
[ApiController]
[Route("api/access-requests")]
[Authorize]
public class AccessRequestsController : ControllerBase
{
    // Texts shown to the user
    private const string PatientNotFoundMessage = "Je hebt geen afspraak met deze patiënt.";
    private const string AlreadyRequestedMessage = "Je hebt al toegang aangevraagd. De patiënt heeft nog niet geantwoord.";
    private const string AlreadyHasAccessMessage = "Je hebt al toegang tot dit dossier.";
    private const string RequestNotFoundMessage = "Deze aanvraag is niet gevonden.";
    private const string AlreadyAnsweredMessage = "Je hebt deze aanvraag al beantwoord.";

    private readonly IAccessRequestService _accessRequestService;

    public AccessRequestsController(IAccessRequestService accessRequestService)
    {
        _accessRequestService = accessRequestService;
    }

    /// <summary>
    /// The logged-in specialist asks access to the medical record of a patient.
    /// </summary>
    /// <response code="201">The request is saved, the patient sees it.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Specialist.</response>
    /// <response code="404">The specialist has no appointment with a patient with this BSN.</response>
    /// <response code="409">The specialist has access already, or the patient has not answered yet.</response>
    [HttpPost]
    [Authorize(Roles = "Specialist")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestAccess(CreateAccessRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accessRequestService.RequestAsync(request.PatientBsn, userId);
        return result switch
        {
            AccessRequestResult.Done => StatusCode(StatusCodes.Status201Created),
            AccessRequestResult.PatientNotFound => NotFound(new { message = PatientNotFoundMessage }),
            AccessRequestResult.AlreadyHasAccess => Conflict(new { message = AlreadyHasAccessMessage }),
            AccessRequestResult.AlreadyRequested => Conflict(new { message = AlreadyRequestedMessage }),
            _ => throw new InvalidOperationException($"Unknown access request result: {result}")
        };
    }

    /// <summary>
    /// Returns the latest request of the logged-in specialist for each patient, with the status and if he has access now.
    /// Patients who gave access without a request are in the list too, without a status.
    /// </summary>
    /// <response code="200">The requests and the access. Empty when there are none.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Specialist.</response>
    [HttpGet("sent")]
    [Authorize(Roles = "Specialist")]
    [ProducesResponseType(typeof(List<SentAccessRequestResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSent()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        return Ok(await _accessRequestService.GetSentAsync(userId));
    }

    /// <summary>
    /// Returns the requests the logged-in patient still has to answer, oldest first.
    /// </summary>
    /// <response code="200">The open requests. Empty when there are none.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    [HttpGet("received")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(List<ReceivedAccessRequestResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetReceived()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        return Ok(await _accessRequestService.GetReceivedAsync(userId));
    }

    /// <summary>
    /// The logged-in patient approves a request. The specialist has access from now on.
    /// </summary>
    /// <response code="204">The specialist has access.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    /// <response code="404">This request does not exist, or it belongs to another patient.</response>
    /// <response code="409">The patient has already answered this request.</response>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve(int id) => AnswerAsync(id, approve: true);

    /// <summary>
    /// The logged-in patient denies a request. The specialist does not get access.
    /// </summary>
    /// <response code="204">The request is denied.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    /// <response code="404">This request does not exist, or it belongs to another patient.</response>
    /// <response code="409">The patient has already answered this request.</response>
    [HttpPost("{id:int}/deny")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Deny(int id) => AnswerAsync(id, approve: false);

    // Approving and denying only differ in the answer
    private async Task<IActionResult> AnswerAsync(int id, bool approve)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accessRequestService.AnswerAsync(id, userId, approve);
        return result switch
        {
            AccessRequestResult.Done => NoContent(),
            AccessRequestResult.RequestNotFound => NotFound(new { message = RequestNotFoundMessage }),
            AccessRequestResult.AlreadyAnswered => Conflict(new { message = AlreadyAnsweredMessage }),
            _ => throw new InvalidOperationException($"Unknown access request result: {result}")
        };
    }
}
