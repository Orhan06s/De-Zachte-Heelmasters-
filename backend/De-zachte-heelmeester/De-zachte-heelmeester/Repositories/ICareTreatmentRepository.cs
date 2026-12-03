namespace De_zachte_heelmeester.Repositories;

public interface ICareTreatmentRepository
{
    Task<bool> ExistsAsync(string careCode);
}