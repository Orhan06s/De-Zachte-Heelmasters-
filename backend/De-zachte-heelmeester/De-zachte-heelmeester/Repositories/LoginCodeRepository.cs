using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class LoginCodeRepository : ILoginCodeRepository
{
    private readonly ApplicationDbContext _context;

    public LoginCodeRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(LoginCode code)
    {
        _context.LoginCodes.Add(code);
        await _context.SaveChangesAsync();
    }

    // Only the newest code of the user counts
    public async Task<LoginCode?> GetLatestAsync(string userId)
    {
        return await _context.LoginCodes
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.LoginCodeId)
            .FirstOrDefaultAsync();
    }

    public async Task AddFailedAttemptAsync(int loginCodeId)
    {
        // Counts up in the database itself, so two requests at the same time both count
        await _context.LoginCodes
            .Where(c => c.LoginCodeId == loginCodeId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.FailedAttempts, c => c.FailedAttempts + 1));
    }

    public async Task<bool> TryMarkAsUsedAsync(int loginCodeId, DateTime usedAt, int maxFailedAttempts)
    {
        // Only updates the code while it is unused and not blocked.
        // If two requests come at the same time, the database lets only one of them win.
        var updated = await _context.LoginCodes
            .Where(c => c.LoginCodeId == loginCodeId && c.UsedAt == null && c.FailedAttempts < maxFailedAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsedAt, usedAt));

        return updated == 1;
    }
}