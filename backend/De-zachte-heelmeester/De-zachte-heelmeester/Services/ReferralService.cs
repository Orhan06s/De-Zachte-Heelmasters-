using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;

namespace De_zachte_heelmeester.Services;

public class ReferralService : IReferralService
{
    private readonly IReferralRepository _referralRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly ICareTreatmentRepository _careTreatmentRepository;

    public ReferralService(IReferralRepository referralRepository, IPatientRepository patientRepository, ICareTreatmentRepository careTreatmentRepository)
    {
        _referralRepository = referralRepository;
        _patientRepository = patientRepository;
        _careTreatmentRepository = careTreatmentRepository;
    }

    public Task<List<ReferralError>> CreateAsync(CreateReferralRequest request, string generalPractitionerUserId)
    {
        throw new NotImplementedException();
    }
    
}