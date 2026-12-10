using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class MedicalRecordRepository : IMedicalRecordRepository
{
    private readonly ApplicationDbContext _context;

    public MedicalRecordRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// DOS-01 AC1: the events of one patient, newest first, with the reactions from old to new.
    /// Only the name and type of an attachment are read, not the file itself, so the timeline stays fast.
    /// </summary>
    public async Task<List<MedicalRecordEntryResponse>> GetTimelineAsync(string patientBsn)
    {
        return await _context.MedicalRecordEntries
            .Where(e => e.PatientBSN == patientBsn)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new MedicalRecordEntryResponse(
                e.MedicalRecordEntryId,
                e.AuthorName,
                e.AuthorRole,
                DateTime.SpecifyKind(e.CreatedAt, DateTimeKind.Utc),
                e.Text,
                e.Attachments
                    .OrderBy(a => a.MedicalRecordAttachmentId)
                    .Select(a => new MedicalRecordAttachmentResponse(a.MedicalRecordAttachmentId, a.FileName, a.ContentType))
                    .ToList(),
                e.Comments
                .OrderBy(c => c.CreatedAt)
                .Select(c => new MedicalRecordCommentResponse(
                    c.MedicalRecordCommentId,
                    c.AuthorName,
                    c.AuthorRole,
                    DateTime.SpecifyKind(c.CreatedAt, DateTimeKind.Utc),
                    c.Text,
                    c.Attachments
                        .OrderBy(a => a.MedicalRecordAttachmentId)
                        .Select(a => new MedicalRecordAttachmentResponse(a.MedicalRecordAttachmentId, a.FileName, a.ContentType))
                        .ToList()))
                    .ToList()))
                .ToListAsync();
    }

    /// <summary>
    /// DOS-01 AC2: one attachment with the file. The event (or the event of the reaction) is loaded as well,
    /// so the service can check whose medical record it is.
    /// </summary>
    public async Task<MedicalRecordAttachment?> GetAttachmentAsync(int attachmentId)
    {
        return await _context.MedicalRecordAttachments
            .Include(a => a.Entry)
            .Include(a => a.Comment).ThenInclude(c => c!.Entry)
            .FirstOrDefaultAsync(a => a.MedicalRecordAttachmentId == attachmentId);
    }
}
