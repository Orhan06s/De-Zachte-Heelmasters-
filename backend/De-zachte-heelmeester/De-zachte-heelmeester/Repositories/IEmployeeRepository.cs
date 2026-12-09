using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface IEmployeeRepository
{
    Task<List<Employee>> GetBySpecializationAsync(string specialization);
    Task<Employee?> GetByUserIdAsync(string userId);
    Task AddAsync(Employee employee);
    Task UpdateAsync(Employee employee);
    Task SetSpecializationsAsync(int employeeId, IEnumerable<string> specializations);
}
