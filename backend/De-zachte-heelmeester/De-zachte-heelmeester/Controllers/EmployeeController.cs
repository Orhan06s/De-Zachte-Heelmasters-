using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace De_zachte_heelmeester.Controllers;

/// <summary>
/// AFS-05: endpoints for an administrative employee to see all agendas and reschedule an appointment.
/// </summary>
[ApiController]
[Route("api/employee")]
[Authorize(Roles = "Medewerker")]
public class EmployeeController : ControllerBase
{
    // Texts shown to the employee
    private const string AppointmentNotFoundMessage = "Deze afspraak bestaat niet.";
    private const string AlreadyStartedMessage = "Deze afspraak is al begonnen of voorbij.";
    private const string InvalidRequestMessage = "Kies een vrij moment op een werkdag van de specialist.";
    private const string SpecialistNotFoundMessage = "Deze specialist voert deze behandeling niet uit.";
    private const string SlotNotAvailableMessage = "Dit moment is niet meer vrij.";
    private const string PatientAlreadyBookedMessage = "De patiënt heeft op dit moment al een afspraak.";

    private readonly IPlanningService _planningService;
    private readonly IAppointmentChangeService _appointmentChangeService;
    private readonly IAppointmentService _appointmentService;

    public EmployeeController(IPlanningService planningService, IAppointmentChangeService appointmentChangeService, IAppointmentService appointmentService)
    {
        _planningService = planningService;
        _appointmentChangeService = appointmentChangeService;
        _appointmentService = appointmentService;
    }

    /// <summary>
    /// AC1: returns the appointments of all specialists on one day, per specialist and earliest first.
    /// </summary>
    /// <response code="200">List of appointments. Empty when there are no appointments on this day.</response>
    /// <response code="400">The date is missing or not a valid date.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Medewerker.</response>
    [HttpGet("agendas")]
    [ProducesResponseType(typeof(List<AgendaItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAgendas([FromQuery, BindRequired] DateOnly date)
    {
        return Ok(await _planningService.GetAgendasAsync(date));
    }

    /// <summary>
    /// AC2: the free moments to reschedule an appointment, at every specialist who does the treatment.
    /// The appointment itself does not block a moment. Without an end date seven days, at most six weeks.
    /// </summary>
    /// <response code="200">List of free moments. OverlapsOwnAppointment is true when the patient already has another appointment then.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Medewerker.</response>
    /// <response code="404">There is no appointment with this id.</response>
    [HttpGet("appointments/{appointmentId:int}/available")]
    [ProducesResponseType(typeof(List<ReferralSlotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailable(int appointmentId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var result = await _appointmentService.GetAvailableSlotsForAppointmentAsync(appointmentId, from, to);
        if (!result.ReferralFound)
        {
            return NotFound(new { message = AppointmentNotFoundMessage });
        }

        return Ok(result.Slots);
    }

    /// <summary>
    /// AC2 and AC3: moves an appointment to a free moment, also with another specialist who does the same treatment.
    /// </summary>
    /// <response code="204">The appointment is on the new moment.</response>
    /// <response code="400">The new moment is not a free moment on a working day of the specialist.</response>
    /// <response code="401">The user is not logged in.</response>
    /// <response code="403">The user does not have the role Medewerker.</response>
    /// <response code="404">There is no appointment with this id, or the specialist does not do this treatment.</response>
    /// <response code="409">The appointment has started, the new moment is already booked,
    /// or the patient already has another appointment at that moment. Nothing changes.</response>
    [HttpPut("appointments/{appointmentId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reschedule(int appointmentId, [FromBody] RescheduleAppointmentRequest request)
    {
        var result = await _appointmentChangeService.RescheduleByEmployeeAsync(appointmentId, request);
        return result switch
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
}
