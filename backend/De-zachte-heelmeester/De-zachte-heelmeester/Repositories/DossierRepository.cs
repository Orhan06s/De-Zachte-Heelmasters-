using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class DossierRepository : IDossierRepository
{
    private readonly ApplicationDbContext _context;

    public DossierRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Returns all dossier events for one patient in chronological order, including attachments and comments.
    /// </summary>
    public async Task<List<DossierEvent>> GetEventsByPatientBsnAsync(string bsn)
    {
        return await _context.DossierEvents
            .Include(e => e.Attachments)
            .Include(e => e.Comments)
            .Where(e => e.PatientBSN == bsn)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Returns one attachment with its parent event, so the service can verify which patient owns it.
    /// </summary>
    public async Task<DossierAttachment?> GetAttachmentByIdAsync(int attachmentId)
    {
        return await _context.DossierAttachments
            .Include(a => a.DossierEvent)
            .FirstOrDefaultAsync(a => a.AttachmentId == attachmentId);
    }
}