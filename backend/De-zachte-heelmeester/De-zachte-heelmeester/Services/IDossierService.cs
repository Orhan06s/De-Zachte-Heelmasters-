namespace De_zachte_heelmeester.Services;

public interface IDossierService
{
    Task<DossierTimelineResult> GetTimelineAsync(string userId, string? requestedBsn = null);
    Task<DossierAttachmentResult> GetAttachmentAsync(string userId, int attachmentId);
}