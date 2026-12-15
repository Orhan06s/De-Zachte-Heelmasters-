using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// Endpoints for a patient to see his own medical record (DOS-01).
/// </summary>
[ApiController]
[Route("api/medical-record")]
[Authorize(Roles = "Patient")]
public class MedicalRecordController : ControllerBase
{
    // Texts shown to the patient
    private const string NoPatientMessage = "Bij dit account zijn geen gegevens van een patiënt gevonden.";
    private const string NoAccessMessage = "Je hebt geen toegang tot dit dossier.";

    private readonly IMedicalRecordService _medicalRecordService;

    public MedicalRecordController(IMedicalRecordService medicalRecordService)
    {
        _medicalRecordService = medicalRecordService;
    }

    /// <summary>
    /// Returns the medical record of the logged-in patient: the events newest first, with the reactions from old to new.
    /// </summary>
    /// <response code="200">The events. Empty when the record has no events yet.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    /// <response code="404">The user has the role Patient, but no patient details.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<MedicalRecordEntryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMedicalRecord()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _medicalRecordService.GetMedicalRecordAsync(userId);
        if (!result.PatientFound)
        {
            return NotFound(new { message = NoPatientMessage });
        }

        return Ok(result.Entries);
    }

    /// <summary>
    /// Returns one attachment of the medical record of the logged-in patient, as the file itself.
    /// </summary>
    /// <response code="200">The file.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient, or the attachment is not in his own record.</response>
    /// <response code="404">The user has the role Patient, but no patient details.</response>
    [HttpGet("attachments/{attachmentId:int}")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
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

        var result = await _medicalRecordService.GetAttachmentAsync(userId, attachmentId);
        return result.Status switch
        {
            AttachmentStatus.Found => File(result.Attachment!.Data, result.Attachment.ContentType),
            AttachmentStatus.PatientNotFound => NotFound(new { message = NoPatientMessage }),
            AttachmentStatus.NoAccess => StatusCode(StatusCodes.Status403Forbidden, new { message = NoAccessMessage }),
            _ => throw new InvalidOperationException($"Unknown attachment status: {result.Status}")
        };
    }
}
