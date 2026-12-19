using System.Security.Claims;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// Endpoints that only a user with the role Huisarts may use.
/// </summary>
[ApiController]
[Route("api/general-practitioner")]
[Authorize(Roles = "Huisarts")]
public class GeneralPractitionerController : ControllerBase
{
    
    private const long MaxRequestSize = 30 * 1024 * 1024; // 5 bijlagen van 5 MB + de rest van het formulier
    private readonly IReferralService _referralService;

    public GeneralPractitionerController(IReferralService referralService)
    {
        _referralService = referralService;
    }
    
    /// <summary>
    /// Start page of the huisarts. The real content follows with the referral user stories.
    /// </summary>
    /// <response code="200">The user has the role Huisarts.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user is logged in but does not have the role Huisarts.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult Get()
    {
        return Ok(new { message = "Startpagina huisarts" });
    }
    
    /// <summary>
    /// Returns all care treatments, so the huisarts can choose a care code for a referral.
    /// Sorted by specialization and then by description.
    /// </summary>
    /// <response code="200">List of care treatments.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Huisarts.</response>
    [HttpGet("care-treatments")]
    [ProducesResponseType(typeof(List<CareTreatmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCareTreatments()
    {
        return Ok(await _referralService.GetCareTreatmentsAsync());
    }

    /// <summary>
    /// Places a referral for a patient. It is saved immediately, there is no draft version.
    /// The huisarts who places it comes from the login, not from the form.
    /// </summary>
    /// <response code="201">The referral is saved.</response>
    /// <response code="400">Something is missing or wrong. Each error says which field it belongs to. Nothing is saved.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Huisarts.</response>
    [HttpPost("referrals")]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateReferral([FromForm] CreateReferralForm form)
    {
        // 1. Wie is de huisarts? Uit de inlog, zoals in AppointmentsController
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        // 2. IFormFile → AttachmentUpload
        var attachments = new List<AttachmentUpload>();
        foreach (var file in form.Attachments)
        {
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            attachments.Add(new AttachmentUpload(Path.GetFileName(file.FileName), file.ContentType, stream.ToArray()));
        }

        // 3. Formulier → request
        var request = new CreateReferralRequest
        {
            PatientBsn = form.PatientBsn ?? string.Empty,
            CareCode = form.CareCode,
            Explanation = form.Explanation,
            Attachments = attachments    
        };

        // 4. Service aanroepen
        var errors = await _referralService.CreateAsync(request, userId);
        if (errors.Count > 0)
        {
            return BadRequest(new { errors });
        }

        return StatusCode(StatusCodes.Status201Created);
    }
}
