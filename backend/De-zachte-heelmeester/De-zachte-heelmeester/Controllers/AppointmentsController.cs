using System.Security.Claims;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// Endpoints for a patient to choose a referral, find free moments for it, book an appointment,
/// and see, cancel or reschedule his appointments (AFS-04).
/// </summary>
[ApiController]
[Route("api/appointments")]
[Authorize(Roles = "Patient")]
public class AppointmentsController : ControllerBase
{
    // Texts shown to the patient
    private const string SlotNotAvailableMessage = "Dit moment is niet meer vrij.";
    private const string ReferralAlreadyUsedMessage = "Voor deze doorverwijzing heb je al een afspraak.";
    private const string PatientAlreadyBookedMessage = "Je hebt op dit moment al een afspraak.";
    private const string ReferralNeededMessage = "Je hebt eerst een doorverwijzing van je huisarts nodig.";
    private const string InvalidRequestMessage = "Kies een vrij moment op een werkdag van de specialist.";
    private const string SpecialistNotFoundMessage = "Deze specialist voert deze behandeling niet uit.";
    private const string AlreadyStartedMessage = "Deze afspraak is al begonnen of voorbij.";
    private const string AppointmentNotFoundMessage = "Deze afspraak bestaat niet.";
    private const string NoAttachmentAccessMessage = "Je hebt geen toegang tot deze bijlage.";
    private const string NoPatientMessage = "Bij dit account zijn geen gegevens van een patiënt gevonden.";

    private readonly IAppointmentService _appointmentService;
    private readonly IAppointmentChangeService _appointmentChangeService;

    public AppointmentsController(IAppointmentService appointmentService, IAppointmentChangeService appointmentChangeService)
    {
        _appointmentService = appointmentService;
        _appointmentChangeService = appointmentChangeService;
    }

    /// <summary>
    /// Returns the referrals of the logged-in patient. An empty list means the patient first needs a referral.
    /// </summary>
    /// <response code="200">List of referrals, newest first. Can be empty.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    [HttpGet("referrals")]
    [ProducesResponseType(typeof(List<ReferralResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetReferrals()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        return Ok(await _appointmentService.GetReferralsAsync(userId));
    }

    /// <summary>
    /// Returns one attachment of a referral of the logged-in patient, as the file itself (VWZ-01 AC2).
    /// </summary>
    /// <response code="200">The file.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient, or the attachment is not in one of his own referrals.</response>
    /// <response code="404">The user has the role Patient, but no patient details.</response>
    [HttpGet("referrals/attachments/{attachmentId:int}")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetReferralAttachment(int attachmentId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _appointmentService.GetReferralAttachmentAsync(userId, attachmentId);
        return result.Status switch
        {
            AttachmentStatus.Found => File(result.Attachment!.Data, result.Attachment.ContentType),
            AttachmentStatus.PatientNotFound => NotFound(new { message = NoPatientMessage }),
            AttachmentStatus.NoAccess => StatusCode(StatusCodes.Status403Forbidden, new { message = NoAttachmentAccessMessage }),
            _ => throw new InvalidOperationException($"Unknown attachment status: {result.Status}")
        };
    }

    /// <summary>
    /// Returns the free moments for a referral of the logged-in patient, from the given date up to and including the end date.
    /// Without an end date seven days, at most six weeks (enough for one month in the calendar).
    /// AFS-04: with reschedule=true the current appointment of the referral does not block a moment.
    /// </summary>
    /// <response code="200">List of free moments. Empty when no specialist has a free moment in this period.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    /// <response code="404">The patient has no referral with this id.</response>
    [HttpGet("available")]
    [ProducesResponseType(typeof(List<ReferralSlotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailable([FromQuery] int referralId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] bool reschedule = false)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _appointmentService.GetAvailableSlotsForReferralAsync(userId, referralId, from, to, reschedule);
        if (!result.ReferralFound)
        {
            return NotFound(new { message = ReferralNeededMessage });
        }

        return Ok(result.Slots);
    }

    /// <summary>
    /// Books an appointment for a referral of the logged-in patient. The duration comes from the care code of the referral.
    /// </summary>
    /// <response code="201">The appointment is saved.</response>
    /// <response code="400">The moment is not a free moment on a working day of the specialist.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user is not a patient.</response>
    /// <response code="404">The patient has no referral with this id, or the specialist does not do this treatment.</response>
    /// <response code="409">The moment is already booked, the referral already has an appointment,
    /// or the patient already has an appointment at that moment. Nothing is saved.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Book([FromBody] BookAppointmentRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _appointmentService.BookAsync(userId, request);

        return result switch
        {
            BookingResult.Booked => StatusCode(StatusCodes.Status201Created),
            BookingResult.InvalidRequest => BadRequest(new { message = InvalidRequestMessage }),
            BookingResult.ReferralNotFound => NotFound(new { message = ReferralNeededMessage }),
            BookingResult.SpecialistNotFound => NotFound(new { message = SpecialistNotFoundMessage }),
            BookingResult.SlotNotAvailable => Conflict(new { message = SlotNotAvailableMessage }),
            BookingResult.ReferralAlreadyUsed => Conflict(new { message = ReferralAlreadyUsedMessage }),
            BookingResult.PatientAlreadyBooked => Conflict(new { message = PatientAlreadyBookedMessage }),
            _ => throw new InvalidOperationException($"Unknown booking result: {result}")
        };
    }

    /// <summary>
    /// AFS-04: returns the appointments of the logged-in patient that are not cancelled, with CanChange per appointment.
    /// </summary>
    /// <response code="200">List of appointments, earliest first. Can be empty.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    [HttpGet("mine")]
    [ProducesResponseType(typeof(List<MyAppointmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        return Ok(await _appointmentChangeService.GetMyAppointmentsAsync(userId));
    }

    /// <summary>
    /// AFS-04: cancels an appointment of the logged-in patient. The moment is free again.
    /// </summary>
    /// <response code="204">The appointment is cancelled.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    /// <response code="404">The patient has no appointment with this id.</response>
    /// <response code="409">The appointment has started or is over. Nothing changes.</response>
    [HttpDelete("{appointmentId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int appointmentId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _appointmentChangeService.CancelAsync(userId, appointmentId);
        return ToResponse(result);
    }

    /// <summary>
    /// AFS-04: moves an appointment of the logged-in patient to a new free moment. The old moment is free again.
    /// </summary>
    /// <response code="204">The appointment is on the new moment.</response>
    /// <response code="400">The new moment is not a free moment on a working day of the specialist.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Patient.</response>
    /// <response code="404">The patient has no appointment with this id, or the specialist does not do this treatment.</response>
    /// <response code="409">The appointment has started, the new moment is already booked,
    /// or the patient already has another appointment at that moment. Nothing changes.</response>
    [HttpPut("{appointmentId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reschedule(int appointmentId, [FromBody] RescheduleAppointmentRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _appointmentChangeService.RescheduleAsync(userId, appointmentId, request);
        return ToResponse(result);
    }

    // Turns the outcome of cancelling or rescheduling into a status code and a message for the patient.
    private IActionResult ToResponse(AppointmentChangeResult result) => result switch
    {
        AppointmentChangeResult.Done => NoContent(),
        AppointmentChangeResult.NotFound => NotFound(new { message = AppointmentNotFoundMessage }),
        AppointmentChangeResult.AlreadyStarted => Conflict(new { message = AlreadyStartedMessage }),
        AppointmentChangeResult.InvalidRequest => BadRequest(new { message = InvalidRequestMessage }),
        AppointmentChangeResult.SpecialistNotFound => NotFound(new { message = SpecialistNotFoundMessage }),
        AppointmentChangeResult.SlotNotAvailable => Conflict(new { message = SlotNotAvailableMessage }),
        AppointmentChangeResult.PatientAlreadyBooked => Conflict(new { message = PatientAlreadyBookedMessage }),
        _ => throw new InvalidOperationException($"Unknown change result: {result}")
    };
}