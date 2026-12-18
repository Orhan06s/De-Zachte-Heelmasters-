using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class AccessRequestRepository : IAccessRequestRepository
{
    private readonly ApplicationDbContext _context;

    public AccessRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(AccessRequest request)
    {
        _context.AccessRequests.Add(request);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> HasRequestWithStatusAsync(string patientBsn, string userId, AccessRequestStatus status)
    {
        return await _context.AccessRequests
            .AnyAsync(r => r.PatientBSN == patientBsn && r.RequestedByUserId == userId && r.Status == status);
    }

    /// <summary>
    /// TOE-02 AC1: the requests the patient still has to answer, oldest first, with the name of the specialist.
    /// </summary>
    public async Task<List<ReceivedAccessRequestResponse>> GetOpenRequestsAsync(string patientBsn)
    {
        return await _context.AccessRequests
            .Where(r => r.PatientBSN == patientBsn && r.Status == AccessRequestStatus.Pending)
            .OrderBy(r => r.RequestedAt)
            .Select(r => new ReceivedAccessRequestResponse(
                r.AccessRequestId,
                _context.Employees
                    .Where(e => e.UserId == r.RequestedByUserId)
                    .Select(e => e.Name)
                    .FirstOrDefault() ?? "Onbekende specialist",
                DateTime.SpecifyKind(r.RequestedAt, DateTimeKind.Utc)))
            .ToListAsync();
    }

    /// <summary>
    /// All requests of one specialist, newest first.
    /// </summary>
    public async Task<List<AccessRequest>> GetSentRequestsAsync(string userId)
    {
        return await _context.AccessRequests
            .Where(r => r.RequestedByUserId == userId)
            .OrderByDescending(r => r.AccessRequestId)
            .ToListAsync();
    }

    public async Task<AccessRequest?> GetByIdAsync(int accessRequestId)
    {
        return await _context.AccessRequests.FirstOrDefaultAsync(r => r.AccessRequestId == accessRequestId);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
