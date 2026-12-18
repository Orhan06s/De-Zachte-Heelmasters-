using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface IAccessRequestRepository
{
    Task AddAsync(AccessRequest request);
    Task<bool> HasRequestWithStatusAsync(string patientBsn, string userId, AccessRequestStatus status);
    Task<List<ReceivedAccessRequestResponse>> GetOpenRequestsAsync(string patientBsn);
    Task<List<AccessRequest>> GetSentRequestsAsync(string userId);
    Task<AccessRequest?> GetByIdAsync(int accessRequestId);
    Task SaveChangesAsync();
}
