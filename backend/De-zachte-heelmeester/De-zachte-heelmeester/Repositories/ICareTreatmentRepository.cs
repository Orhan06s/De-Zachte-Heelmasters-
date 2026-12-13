using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface ICareTreatmentRepository
{
    Task<bool> ExistsAsync(string careCode);
    Task<List<CareTreatment>> GetAllAsync();
}