using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class LoginLinkRepository : ILoginLinkRepository
{
    private readonly ApplicationDbContext _context;

    public LoginLinkRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(LoginLink link)
    {
        _context.LoginLinks.Add(link);
        await _context.SaveChangesAsync();
    }

    public async Task<LoginLink?> GetByTokenHashAsync(string tokenHash)
    {
        return await _context.LoginLinks
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.TokenHash == tokenHash);
    }

    public async Task<bool> TryMarkAsUsedAsync(int loginLinkId, DateTime usedAt)
    {
        // Only updates the link while UsedAt is still empty.
        // If two requests come at the same time, the database lets only one of them win.
        var updated = await _context.LoginLinks
            .Where(l => l.LoginLinkId == loginLinkId && l.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.UsedAt, usedAt));

        return updated == 1;
    }
}