using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface IDossierRepository
{
    Task<List<DossierEvent>> GetEventsByPatientBsnAsync(string bsn);
    Task<DossierAttachment?> GetAttachmentByIdAsync(int attachmentId);
}