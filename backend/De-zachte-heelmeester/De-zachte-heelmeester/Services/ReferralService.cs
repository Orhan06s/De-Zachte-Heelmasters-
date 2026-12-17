using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Validators;

namespace De_zachte_heelmeester.Services;

public class ReferralService : IReferralService
{
    public const int MaxExplanationLength = 2000;
    
    private readonly IReferralRepository _referralRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly ICareTreatmentRepository _careTreatmentRepository;

    public ReferralService(
        IReferralRepository referralRepository,
        IPatientRepository patientRepository,
        ICareTreatmentRepository careTreatmentRepository)
    {
        _referralRepository = referralRepository;
        _patientRepository = patientRepository;
        _careTreatmentRepository = careTreatmentRepository;
    }

    public async Task<List<ReferralError>> CreateAsync(CreateReferralRequest request, string generalPractitionerUserId)
    {
        var errors = new List<ReferralError>();

        // Zorgcode: eerst leeg, dan onbekend
        if (string.IsNullOrWhiteSpace(request.CareCode))
            errors.Add(new ReferralError("careCode", "Kies een zorgcode."));
        else if (!await _careTreatmentRepository.ExistsAsync(request.CareCode))
            errors.Add(new ReferralError("careCode", "Deze zorgcode bestaat niet."));

        // Patient: first check BSN, then search (VWZ-02)
        Patient? patient = null;
        if (!BsnValidator.IsValid(request.PatientBsn))
            errors.Add(new ReferralError("patientBsn", "Vul een geldig BSN in."));
        else
            patient = await _patientRepository.GetByBsnAsync(request.PatientBsn);

        // Toelichting (mag leeg zijn)
        if (request.Explanation?.Length > MaxExplanationLength)
            errors.Add(new ReferralError("explanation", $"De toelichting mag maximaal {MaxExplanationLength} tekens zijn."));

        // Bijlagen: de validator wil AttachmentInfo, de request heeft AttachmentUpload
        var attachmentInfos = request.Attachments
            .Select(a => new AttachmentInfo(a.FileName, a.ContentType, a.Data.Length))
            .ToList();
        foreach (var message in AttachmentValidator.Validate(attachmentInfos))
            errors.Add(new ReferralError("attachments", message));

        if (errors.Count > 0)
            return errors;

        // Unknown BSN: create patient without account (VWZ-02, AC1)
        if (patient == null)
            await _patientRepository.AddAsync(new Patient { BSN = request.PatientBsn });

        // Als alles klopt maken van doorverwijzing
        var referral = new Referral
        {
            PatientBSN = request.PatientBsn,
            CareCode = request.CareCode,
            Explanation = string.IsNullOrWhiteSpace(request.Explanation) ? null : request.Explanation.Trim(),
            CreatedByUserId = generalPractitionerUserId,
            CreatedAt = DateTime.UtcNow,
            Attachments = request.Attachments.Select(a => new ReferralAttachment
            {
                FileName = a.FileName,
                ContentType = a.ContentType,
                Size = a.Data.Length,
                Data = a.Data
            }).ToList()
        };

        await _referralRepository.AddAsync(referral);

        return errors;
    }
    
    public async Task<List<CareTreatmentResponse>> GetCareTreatmentsAsync()
    {
        var careTreatments = await _careTreatmentRepository.GetAllAsync();

        return careTreatments
            .Select(c => new CareTreatmentResponse(c.CareCode, c.Specialization, c.Description))
            .ToList();
    }
}