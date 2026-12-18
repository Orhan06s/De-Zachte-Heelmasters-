using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

public interface IAccessRequestService
{
    Task<AccessRequestResult> RequestAsync(string patientBsn, string specialistUserId);
    Task<List<SentAccessRequestResponse>> GetSentAsync(string specialistUserId);
    Task<List<ReceivedAccessRequestResponse>> GetReceivedAsync(string patientUserId);
}
