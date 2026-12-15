using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// The medical record of the logged-in patient. The patient follows from the login, never from the address,
/// so the patient can only see his own record (DOS-01 AC3).
/// </summary>
public class MedicalRecordService : IMedicalRecordService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IMedicalRecordRepository _medicalRecordRepository;

    public MedicalRecordService(IPatientRepository patientRepository, IMedicalRecordRepository medicalRecordRepository)
    {
        _patientRepository = patientRepository;
        _medicalRecordRepository = medicalRecordRepository;
    }

    public async Task<MedicalRecordResult> GetMedicalRecordAsync(string userId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return new MedicalRecordResult(false, new List<MedicalRecordEntryResponse>());
        }

        var entries = await _medicalRecordRepository.GetTimelineAsync(patient.BSN);
        return new MedicalRecordResult(true, entries);
    }

    /// <summary>
    /// DOS-01 AC2 and AC3: the attachment only when it is in the record of the logged-in patient.
    /// An attachment that does not exist gives NoAccess as well, so nobody can find out which ids exist.
    /// </summary>
    public async Task<AttachmentResult> GetAttachmentAsync(string userId, int attachmentId)
    {
        var patient = await _patientRepository.GetByUserIdAsync(userId);
        if (patient == null)
        {
            return new AttachmentResult(AttachmentStatus.PatientNotFound, null);
        }

        var attachment = await _medicalRecordRepository.GetAttachmentAsync(attachmentId);
        var ownerBsn = attachment?.Entry?.PatientBSN ?? attachment?.Comment?.Entry.PatientBSN;
        if (attachment == null || ownerBsn != patient.BSN)
        {
            return new AttachmentResult(AttachmentStatus.NoAccess, null);
        }

        return new AttachmentResult(AttachmentStatus.Found, attachment);
    }
}
