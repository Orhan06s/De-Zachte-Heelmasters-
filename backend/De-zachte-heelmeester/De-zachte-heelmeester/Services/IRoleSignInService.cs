using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

public interface IRoleSignInService
{
    Task<IList<string>> GetRolesAsync(User user);
    Task SignInAsync(User user);
    Task<bool> SignInAsRoleAsync(User user, string role);
}