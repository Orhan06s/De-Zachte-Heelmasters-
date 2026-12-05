using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// Loads the medical dossier timeline and attachments for the logged-in patient,
/// and blocks access to another patient's dossier.
/// </summary>
public class DossierService : IDossierService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IDossierRepository _dossierRepository;

    public DossierService(IPatientRepository patientRepository, IDossierRepository dossierRepository)
    {
        _patientRepository = patientRepository;
        _dossierRepository = dossierRepository;
    }

    /// <summary>
    /// Returns the timeline of the logged-in patient in chronological order (AC1).
    /// Returns Forbidden without data when requestedBsn belongs to another patient (AC3).
    /// </summary>
    public async Task<DossierTimelineResult> GetTimelineAsync(string userId, string? requestedBsn = null)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return new DossierTimelineResult(DossierAccessStatus.PatientNotFound, new List<DossierEventResponse>());
        }

        if (!string.IsNullOrWhiteSpace(requestedBsn) && requestedBsn != patient.BSN)
        {
            return new DossierTimelineResult(DossierAccessStatus.Forbidden, new List<DossierEventResponse>());
        }

        var events = await _dossierRepository.GetEventsByPatientBsnAsync(patient.BSN);
        var items = events
            .OrderBy(e => e.CreatedAt)
            .Select(e => new DossierEventResponse(
                e.EventId,
                e.AuthorName,
                e.AuthorRole,
                e.Content,
                e.CreatedAt,
                e.Attachments
                    .Select(a => new DossierAttachmentResponse(a.AttachmentId, a.FileName, a.ContentType))
                    .ToList(),
                e.Comments
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new DossierCommentResponse(c.CommentId, c.AuthorName, c.AuthorRole, c.Content, c.CreatedAt))
                    .ToList()))
            .ToList();

        return new DossierTimelineResult(DossierAccessStatus.Allowed, items);
    }

    /// <summary>
    /// Returns one attachment (photo or PDF) when it belongs to the logged-in patient (AC2).
    /// Returns Forbidden when the attachment belongs to another patient (AC3).
    /// </summary>
    public async Task<DossierAttachmentResult> GetAttachmentAsync(string userId, int attachmentId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return new DossierAttachmentResult(DossierAccessStatus.PatientNotFound, null, null, null);
        }

        var attachment = await _dossierRepository.GetAttachmentByIdAsync(attachmentId);
        if (attachment == null)
        {
            return new DossierAttachmentResult(DossierAccessStatus.NotFound, null, null, null);
        }

        if (attachment.DossierEvent.PatientBSN != patient.BSN)
        {
            return new DossierAttachmentResult(DossierAccessStatus.Forbidden, null, null, null);
        }

        return new DossierAttachmentResult(
            DossierAccessStatus.Allowed,
            attachment.FileName,
            attachment.ContentType,
            attachment.Data);
    }
}