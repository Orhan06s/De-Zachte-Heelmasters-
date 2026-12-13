using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

public interface IAccountManagementService
{
    Task<List<AccountError>> CreateEmployeeAccountAsync(CreateAccountRequest request);
    Task<List<AccountError>> ChangeUserRoleAsync(string userId, string newRole, List<string>? specializations = null);
    Task<List<UserRoleOverview>> GetAllUsersAsync();
    List<string> GetSpecializations();
    Task<List<UserRoleOverview>> GetAllUsersAsync(UserFilter filter);
}