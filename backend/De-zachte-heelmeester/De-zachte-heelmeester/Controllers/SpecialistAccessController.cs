using System.Security.Claims;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace De_zachte_heelmeester.Controllers;

[ApiController]
[Route("api/specialist/access")]
[Authorize(Roles = "Specialist")]
public class SpecialistAccessController(IPatientAccessService service, IMedicalRecordService records) : ControllerBase
{
    // Check permission on every record or attachment request.
    [HttpGet("{patientUserId}/record")]
    public async Task<IActionResult> Record(string patientUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        if (!await service.CanAccessAsync(userId, patientUserId)) return Forbid();
        var result = await records.GetMedicalRecordAsync(patientUserId);
        return result.PatientFound ? Ok(result.Entries) : NotFound();
    }

    [HttpGet("{patientUserId}/record/attachments/{attachmentId:int}")]
    public async Task<IActionResult> Attachment(string patientUserId, int attachmentId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        if (!await service.CanAccessAsync(userId, patientUserId)) return Forbid();
        var result = await records.GetAttachmentAsync(patientUserId, attachmentId);
        return result.Status == AttachmentStatus.Found
            ? File(result.Attachment!.Data, result.Attachment.ContentType) : Forbid();
    }

    [HttpGet("{patientUserId}")]
    public async Task<IActionResult> Check(string patientUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        return await service.CanAccessAsync(userId, patientUserId) ? NoContent() : Forbid();
    }
}
