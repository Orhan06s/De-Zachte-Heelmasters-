using System.Security.Claims;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// Endpoints for a patient to view his own medical dossier timeline and open attachments (DOS-01).
/// </summary>
[ApiController]
[Route("api/dossier")]
[Authorize(Roles = "Patient")]
public class DossierController : ControllerBase
{
    private const string NoPatientMessage = "Bij dit account zijn geen patiëntgegevens gevonden.";
    private const string ForbiddenMessage = "Je hebt geen toegang tot het medisch dossier van een andere patiënt.";
    private const string AttachmentNotFoundMessage = "De bijlage is niet gevonden.";

    private readonly IDossierService _dossierService;

    public DossierController(IDossierService dossierService)
    {
        _dossierService = dossierService;
    }

    /// <summary>
    /// Returns the timeline of the logged-in patient's own medical dossier.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<DossierEventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetOwnTimeline() => GetTimelineInternalAsync(null);

    /// <summary>
    /// Returns the timeline for the given BSN only if it belongs to the logged-in patient.
    /// </summary>
    [HttpGet("{bsn}")]
    [ProducesResponseType(typeof(List<DossierEventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetTimelineByBsn(string bsn) => GetTimelineInternalAsync(bsn);

    /// <summary>
    /// Opens an attachment (photo or PDF) inline in the browser if it belongs to the logged-in patient.
    /// </summary>
    [HttpGet("attachments/{attachmentId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttachment(int attachmentId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _dossierService.GetAttachmentAsync(userId, attachmentId);

        return result.Status switch
        {
            DossierAccessStatus.PatientNotFound => NotFound(new { message = NoPatientMessage }),
            DossierAccessStatus.NotFound => NotFound(new { message = AttachmentNotFoundMessage }),
            DossierAccessStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = ForbiddenMessage }),
            _ => ReturnInlineFile(result)
        };
    }

    private async Task<IActionResult> GetTimelineInternalAsync(string? requestedBsn)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _dossierService.GetTimelineAsync(userId, requestedBsn);

        return result.Status switch
        {
            DossierAccessStatus.PatientNotFound => NotFound(new { message = NoPatientMessage }),
            DossierAccessStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = ForbiddenMessage }),
            _ => Ok(result.Events)
        };
    }

    // Inline Content-Disposition lets the browser open photos and PDFs directly instead of forcing a download.
    private IActionResult ReturnInlineFile(DossierAttachmentResult result)
    {
        Response.Headers.ContentDisposition = $"inline; filename=\"{result.FileName}\"";
        return File(result.Data!, result.ContentType!);
    }
}