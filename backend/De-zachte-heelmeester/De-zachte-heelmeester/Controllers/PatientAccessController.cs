using System.Security.Claims;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace De_zachte_heelmeester.Controllers;

[ApiController]
[Route("api/patient/access")]
[Authorize(Roles = "Patient")]
public class PatientAccessController(IPatientAccessService service, De_zachte_heelmeester.Repositories.IPatientAccessRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        var items = await service.ListAsync(userId);
        return items == null ? NotFound() : Ok(items);
    }

    [HttpGet("specialists")]
    public async Task<IActionResult> Specialists() => Ok(await repository.AvailableAsync());

    [HttpPost("{employeeId:int}")]
    public async Task<IActionResult> Grant(int employeeId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        return Result(await service.GrantAsync(userId, employeeId));
    }

    [HttpDelete("{employeeId:int}")]
    public async Task<IActionResult> Revoke(int employeeId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        return Result(await service.RevokeAsync(userId, employeeId));
    }

    private IActionResult Result(AccessResult result) => result switch
    {
        AccessResult.Success => NoContent(),
        AccessResult.PatientNotFound => NotFound(),
        _ => BadRequest(new { message = "Deze gebruiker is geen specialist." })
    };
}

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
