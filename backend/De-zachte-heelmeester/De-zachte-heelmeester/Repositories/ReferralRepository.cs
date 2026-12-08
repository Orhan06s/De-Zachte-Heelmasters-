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
            .Include(r => r.CareTreatment)
            .Where(r => r.PatientBSN == bsn)
            .OrderByDescending(r => r.ReferralId)
            .ToListAsync();
    }

    // AFS-01 AC5: an appointment counts until it is cancelled, also when it is over.
    public async Task<bool> HasActiveAppointmentAsync(int referralId)
    {
        return await _context.Appointments
            .AnyAsync(a => a.ReferralId == referralId && a.Status != AppointmentStatus.Cancelled);
    }

    // AFS-01 AC5: the referrals of the patient that already have an appointment, with the same rule as HasActiveAppointmentAsync().
    public async Task<List<int>> GetIdsWithActiveAppointmentAsync(string bsn)
    {
        return await _context.Appointments
            .Where(a => a.PatientBSN == bsn && a.Status != AppointmentStatus.Cancelled)
            .Select(a => a.ReferralId)
            .Distinct()
            .ToListAsync();
    }
}
