using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class ReferralRepository : IReferralRepository
{
    private readonly ApplicationDbContext _context;

    public ReferralRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // The care treatment is loaded as well, because the specialism and the duration come from there.
    public async Task<Referral?> GetByIdAsync(int referralId)
    {
        return await _context.Referrals
            .Include(r => r.CareTreatment)
            .FirstOrDefaultAsync(r => r.ReferralId == referralId);
    }

    public async Task<List<Referral>> GetByPatientBsnAsync(string bsn)
    {
        return await _context.Referrals
            .Where(r => r.PatientBSN == bsn)
            .OrderByDescending(r => r.ReferralId)
            .Select(r => new Referral
            {
                ReferralId = r.ReferralId,
                PatientBSN = r.PatientBSN,
                CareCode = r.CareCode,
                CareTreatment = r.CareTreatment,
                Explanation = r.Explanation,
                CreatedByUserId = r.CreatedByUserId,
                CreatedAt = r.CreatedAt,
                Attachments = r.Attachments
                    .Select(a => new ReferralAttachment
                    {
                        ReferralAttachmentId = a.ReferralAttachmentId,
                        ReferralId = a.ReferralId,
                        FileName = a.FileName,
                        ContentType = a.ContentType,
                        Size = a.Size
                    })
                    .ToList()
            })
            .ToListAsync();
    }
    
    public async Task AddAsync(Referral referral)
    {
        _context.Referrals.Add(referral);
        await _context.SaveChangesAsync();
    }
}
