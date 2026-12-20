using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// TOE-02: a specialist asks access to a medical record and the patient answers.
/// </summary>
public class AccessRequestService : IAccessRequestService
{
    private readonly IAccessRequestRepository _accessRequestRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IPatientAccessRepository _patientAccessRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IAppointmentRepository _appointmentRepository;

    public AccessRequestService(
        IAccessRequestRepository accessRequestRepository,
        IPatientRepository patientRepository,
        IPatientAccessRepository patientAccessRepository,
        IEmployeeRepository employeeRepository,
        IAppointmentRepository appointmentRepository)
    {
        _accessRequestRepository = accessRequestRepository;
        _patientRepository = patientRepository;
        _patientAccessRepository = patientAccessRepository;
        _employeeRepository = employeeRepository;
        _appointmentRepository = appointmentRepository;
    }

    /// <summary>
    /// AC1: saves the request, unless the specialist has access already or is still waiting for an answer.
    /// Only for a patient he has an appointment with. Without one the answer is the same as for an unknown BSN,
    /// so he cannot find out who is a patient.
    /// </summary>
    public async Task<AccessRequestResult> RequestAsync(string patientBsn, string specialistUserId)
    {
        var patient = await _patientRepository.GetByBsnAsync(patientBsn);
        if (patient == null || !await _appointmentRepository.HasAppointmentAsync(patient.BSN, specialistUserId))
        {
            return AccessRequestResult.PatientNotFound;
        }

        if (await _patientAccessRepository.CanAccessAsync(patient.BSN, specialistUserId))
        {
            return AccessRequestResult.AlreadyHasAccess;
        }

        if (await _accessRequestRepository.HasRequestWithStatusAsync(patient.BSN, specialistUserId, AccessRequestStatus.Pending))
        {
            return AccessRequestResult.AlreadyRequested;
        }

        await _accessRequestRepository.AddAsync(new AccessRequest
        {
            PatientBSN = patient.BSN,
            RequestedByUserId = specialistUserId,
            RequestedAt = DateTime.UtcNow
        });
        return AccessRequestResult.Done;
    }

    /// <summary>
    /// What the specialist sees: only his latest request for each patient, and if he has access now.
    /// Also the patients who gave access themselves (TOE-01), without a request.
    /// </summary>
    public async Task<List<SentAccessRequestResponse>> GetSentAsync(string specialistUserId)
    {
        var requests = await _accessRequestRepository.GetSentRequestsAsync(specialistUserId);
        var accessibleBsns = await _patientAccessRepository.GetAccessibleBsnsAsync(specialistUserId);

        var responses = requests
            .DistinctBy(r => r.PatientBSN)
            .Select(r => new SentAccessRequestResponse(r.PatientBSN, r.Status.ToString(), accessibleBsns.Contains(r.PatientBSN)))
            .ToList();

        var bsnsWithoutRequest = accessibleBsns.Except(responses.Select(r => r.PatientBsn)).ToList();
        responses.AddRange(bsnsWithoutRequest.Select(bsn => new SentAccessRequestResponse(bsn, null, true)));

        return responses;
    }

    /// <summary>
    /// AC1: the open requests of the logged-in patient. Empty when the account has no patient details.
    /// </summary>
    public async Task<List<ReceivedAccessRequestResponse>> GetReceivedAsync(string patientUserId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(patientUserId);
        return patient == null
            ? new List<ReceivedAccessRequestResponse>()
            : await _accessRequestRepository.GetOpenRequestsAsync(patient.BSN);
    }

    /// <summary>
    /// AC2 and AC3: the patient approves or denies a request. Only his own requests, and only once.
    /// The request of another patient gives RequestNotFound, so nobody can find out which ids exist.
    /// Approving puts the specialist on the access list of the patient (TOE-01), denying takes him off it.
    /// </summary>
    public async Task<AccessRequestResult> AnswerAsync(int accessRequestId, string patientUserId, bool approve)
    {
        var patient = await _patientRepository.GetByUserIdAsync(patientUserId);
        var request = await _accessRequestRepository.GetByIdAsync(accessRequestId);
        if (patient == null || request == null || request.PatientBSN != patient.BSN)
        {
            return AccessRequestResult.RequestNotFound;
        }

        if (request.Status != AccessRequestStatus.Pending)
        {
            return AccessRequestResult.AlreadyAnswered;
        }

        // An account without employee details cannot be on the list of TOE-01
        var employee = await _employeeRepository.GetByUserIdAsync(request.RequestedByUserId);
        if (employee == null)
        {
            return AccessRequestResult.RequestNotFound;
        }

        // First the access, then the status. Doing this twice changes nothing, so the patient can try again if saving fails
        if (approve)
        {
            await _patientAccessRepository.GrantAsync(patient.BSN, employee.EmployeeId);
        }
        else
        {
            // AC3: the patient may have given access on his own list (TOE-01) while the request was still open
            await _patientAccessRepository.RevokeAsync(patient.BSN, employee.EmployeeId);
        }

        request.Status = approve ? AccessRequestStatus.Approved : AccessRequestStatus.Denied;
        request.AnsweredAt = DateTime.UtcNow;
        await _accessRequestRepository.SaveChangesAsync();
        return AccessRequestResult.Done;
    }
}
