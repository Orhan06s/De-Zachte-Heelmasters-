using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface IMedicalRecordRepository
{
    Task<List<MedicalRecordEntryResponse>> GetTimelineAsync(string patientBsn);
    Task<MedicalRecordAttachment?> GetAttachmentAsync(int attachmentId);
}
