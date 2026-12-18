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

    public AccessRequestService(
        IAccessRequestRepository accessRequestRepository,
        IPatientRepository patientRepository,
        IPatientAccessRepository patientAccessRepository)
    {
        _accessRequestRepository = accessRequestRepository;
        _patientRepository = patientRepository;
        _patientAccessRepository = patientAccessRepository;
    }

    /// <summary>
    /// AC1: saves the request, unless the specialist has access already or is still waiting for an answer.
    /// </summary>
    public async Task<AccessRequestResult> RequestAsync(string patientBsn, string specialistUserId)
    {
        var patient = await _patientRepository.GetByBsnAsync(patientBsn);
        if (patient == null)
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
    /// </summary>
    public async Task<List<SentAccessRequestResponse>> GetSentAsync(string specialistUserId)
    {
        var requests = await _accessRequestRepository.GetSentRequestsAsync(specialistUserId);

        var responses = new List<SentAccessRequestResponse>();
        foreach (var request in requests.DistinctBy(r => r.PatientBSN))
        {
            var hasAccess = await _patientAccessRepository.CanAccessAsync(request.PatientBSN, specialistUserId);
            responses.Add(new SentAccessRequestResponse(request.PatientBSN, request.Status.ToString(), hasAccess));
        }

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
}
