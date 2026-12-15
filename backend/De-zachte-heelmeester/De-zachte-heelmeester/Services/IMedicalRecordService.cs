namespace De_zachte_heelmeester.Services;

public interface IMedicalRecordService
{
    Task<MedicalRecordResult> GetMedicalRecordAsync(string userId);
    Task<AttachmentResult> GetAttachmentAsync(string userId, int attachmentId);
}
