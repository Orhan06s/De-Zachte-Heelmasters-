using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

public interface IReferralService
{
    Task<List<ReferralError>> CreateAsync(CreateReferralRequest request, string generalPractitionerUserId);
    Task<List<CareTreatmentResponse>> GetCareTreatmentsAsync();
}