using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string userId);
    Task<User?> GetByEmailAsync(string email);
    Task<string?> CreateAsync(string email, string password);
    Task<List<string>> GetRolesAsync(string userId);
    Task AddToRoleAsync(string userId, string role);
    Task RemoveFromRolesAsync(string userId, IEnumerable<string> roles);
    Task<List<UserRoleOverview>> GetAllUsersWithRolesAsync();
}