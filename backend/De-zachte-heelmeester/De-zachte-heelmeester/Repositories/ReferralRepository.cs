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

    // AFS-01 AC5: an appointment counts until it is cancelled, also when it is over.
    public async Task<bool> HasActiveAppointmentAsync(int referralId)
    {
        return await _context.Appointments
            .AnyAsync(a => a.ReferralId == referralId && a.Status != AppointmentStatus.Cancelled);
    }

    // AFS-01 AC5: the appointments of the patient that are not cancelled, with the same rule as HasActiveAppointmentAsync().
    // The time slot and the specialist are loaded as well, so the patient sees when and where the appointment is.
    public async Task<List<Appointment>> GetActiveAppointmentsAsync(string bsn)
    {
        return await _context.Appointments
            .Include(a => a.TimeSlot)
            .ThenInclude(t => t.Employee)
            .Where(a => a.PatientBSN == bsn && a.Status != AppointmentStatus.Cancelled)
            .ToListAsync();
    }

    // VWZ-01 AC2: one attachment with the file itself. The referral is loaded as well,
    // so the service can check that the attachment belongs to the patient.
    public async Task<ReferralAttachment?> GetAttachmentAsync(int attachmentId)
    {
        return await _context.ReferralAttachments
            .Include(a => a.Referral)
            .FirstOrDefaultAsync(a => a.ReferralAttachmentId == attachmentId);
    }
}
